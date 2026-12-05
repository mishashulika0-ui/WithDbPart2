using System.Security.Claims;
using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using p48_lessons_asp.Data;
using p48_lessons_asp.DTO.User;
using p48_lessons_asp.Extensions;
using p48_lessons_asp.Models.UserRequestModels;
using p48_lessons_asp.Services.Email;
using p48_lessons_asp.Services.Kdf;
using p48_lessons_asp.Services.Random;
using p48_lessons_asp.Services.Token;

namespace p48_lessons_asp.Controllers
{
    public class UpdateProfileRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LaststName { get; set; } = string.Empty;
        public DateTime BirthdayDate { get; set; }
    }

    public class UpdateProfileValidator : AbstractValidator<UpdateProfileRequest>
    {
        public UpdateProfileValidator()
        {
            RuleFor(m => m.FirstName)
                .NotEmpty().WithMessage("First name is required")
                .MaximumLength(50).WithMessage("First name must not exceed 50 characters");

            RuleFor(m => m.LaststName)
                .NotEmpty().WithMessage("Last name is required")
                .MaximumLength(50).WithMessage("Last name must not exceed 50 characters");

            RuleFor(m => m.BirthdayDate)
                .NotEmpty().WithMessage("Birthday date is required")
                .LessThan(DateTime.UtcNow).WithMessage("Birthday date must be in the past")
                .GreaterThan(new DateTime(1900, 1, 1)).WithMessage("Birthday date is invalid");
        }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly DataContext _db;
        private readonly IValidator<CreateUserRequest> _userValidator;
        private readonly IValidator<UpdateProfileRequest> _profileValidator;
        private readonly IKdfService _kdfService;
        private readonly IRandomService _randomService;
        private readonly ILogger<UserController> _logger;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;
        private readonly ITokenService _tokenService;

        public UserController(
            DataContext db,
            IValidator<CreateUserRequest> userValidator,
            IValidator<UpdateProfileRequest> profileValidator,
            IRandomService randomService,
            IKdfService kdfService,
            ILogger<UserController> logger,
            IMapper mapper,
            IEmailService emailService,
            ITokenService tokenService)
        {
            _db = db;
            _userValidator = userValidator;
            _profileValidator = profileValidator;
            _randomService = randomService;
            _kdfService = kdfService;
            _logger = logger;
            _mapper = mapper;
            _emailService = emailService;
            _tokenService = tokenService;
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetCurrentProfile()
        {
            var userId = HttpContext.User.GetUserId();
            if (userId == Guid.Empty)
                return Unauthorized(new { StatusCode = 401, Message = "Invalid token" });

            var user = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);

            if (user == null)
                return NotFound(new { StatusCode = 404, Message = "User not found" });

            return Ok(new
            {
                StatusCode = 200,
                Message = "Ok",
                Data = _mapper.Map<UserDto>(user)
            });
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest model)
        {
            var validationResult = _profileValidator.GetErrors(model);
            if (validationResult != null)
            {
                return new ObjectResult(new
                {
                    StatusCode = 400,
                    Message = "Validation error",
                    Errors = validationResult
                }) { StatusCode = 400 };
            }

            var userId = HttpContext.User.GetUserId();
            if (userId == Guid.Empty)
                return Unauthorized(new { StatusCode = 401, Message = "Invalid token" });

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
            if (user == null)
                return NotFound(new { StatusCode = 404, Message = "User not found" });

            user.FirstName = model.FirstName;
            user.LaststName = model.LaststName;
            user.BirthdayDate = model.BirthdayDate;

            await _db.SaveChangesAsync();

            return Ok(new
            {
                StatusCode = 200,
                Message = "Profile updated",
                Data = _mapper.Map<UserDto>(user)
            });
        }

        [HttpPost]
        public async Task<IActionResult> CreateNewUser([FromBody] CreateUserRequest model)
        {
            var validationResult = await _userValidator.GetErrorsAsync(model);
            if (validationResult != null)
            {
                return new ObjectResult(new
                {
                    StatusCode = 400,
                    Message = "Validation error",
                    Errors = validationResult
                }) { StatusCode = 400 };
            }

            var salt = _randomService.RandomString(10);
            Data.Entity.User newUser = new()
            {
                Login = model.Login,
                PasswordHash = _kdfService.GetDerivedKey(model.Password, salt),
                PasswordSalt = salt,
                Email = model.Email,
                EmailVerificationCode = _randomService.ConfirmCode(6),
                EmailVerificationCodeExpires = DateTime.UtcNow.AddMinutes(10)
            };

            var sendResult = await _emailService.SendEmailAsync(
                model.Email,
                "Welcome to our API",
                $"Your verification code: {newUser.EmailVerificationCode}");

            try
            {
                _db.Users.Add(newUser);
                await _db.SaveChangesAsync();
                _logger.LogInformation("Successfully created new User with ID: {userId}", newUser.Id);

                var tokenPairData = await _tokenService.CreateSessionAsync(newUser);

                return new ObjectResult(new
                {
                    StatusCode = 201,
                    Message = "User created",
                    Data = _mapper.Map<UserDto>(newUser),
                    Tokens = tokenPairData
                }) { StatusCode = 201 };
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogError(ex, "New user not saved. Database trouble");
                return new ObjectResult(new
                {
                    StatusCode = 503,
                    Message = "Service unavaliable",
                    data = (object)null!
                }) { StatusCode = StatusCodes.Status503ServiceUnavailable };
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            if (id == Guid.Empty)
            {
                return new ObjectResult(new
                {
                    StatusCode = 400,
                    Message = "Validation error",
                    Errors = new[] { "User id is required" }
                }) { StatusCode = 400 };
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);
            if (user == null)
                return NotFound(new { StatusCode = 404, Message = "User not found" });

            user.DeletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                StatusCode = 200,
                Message = "User deleted",
                Data = new { Id = user.Id }
            });
        }
    }
}