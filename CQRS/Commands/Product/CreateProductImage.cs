using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using p48_lessons_asp.DTO.Product;

namespace p48_lessons_asp.CQRS.Commands.Product;

public class CreateProductImageRequest : IRequest<ProductImageDto?>
{
    public Guid ProductId { get; set; }
    public IFormFile Image { get; set; } = null!;
}

public class CreateProductImageValidator : AbstractValidator<CreateProductImageRequest>
{
    public CreateProductImageValidator()
    {
        RuleFor(img => img.ProductId)
            .NotEmpty().WithMessage("ProductId is required");

        RuleFor(img => img.Image)
            .NotNull().WithMessage("Image file is required")
            .Must(img => img.Length > 0).WithMessage("Image file is empty")
            .Must(img => img.Length <= 5 * 1024 * 1024).WithMessage("File size must be less than or equal 5MB")
            .Must(img => img.ContentType.StartsWith("image/")).WithMessage("File must be an image");
    }
}