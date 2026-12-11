using AutoMapper;
using MediatR;
using p48_lessons_asp.CQRS.Commands.Product;
using p48_lessons_asp.Data;
using p48_lessons_asp.DTO.Product;
using p48_lessons_asp.Services.Slug;

namespace p48_lessons_asp.CQRS.Handlers.Command.Product;

public class CreateProductHandler : IRequestHandler<CreateProductRequest, ProductDto?>
{
    private readonly DataContext _db;
    private readonly IMapper _mapper;
    private readonly ISlugService _slugService;
    private readonly ILogger<CreateProductHandler> _logger;

    public CreateProductHandler(DataContext db, IMapper mapper, ISlugService slugService, ILogger<CreateProductHandler> logger)
    {
        _db = db;
        _mapper = mapper;
        _slugService = slugService;
        _logger = logger;
    }

    public async Task<ProductDto?> Handle(CreateProductRequest request, CancellationToken cancellationToken)
    {
        Data.Entity.Product product = new()
        {
            Name = request.Name,
            Slug = _slugService.GetSlug(request.Name),
            CategoryId = request.CategoryId,
            Price = request.Price,
            Description = request.Description
        };

        try
        {
            _db.Products.Add(product);
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Successfully created new product: {id}", product.Id);
            return _mapper.Map<ProductDto>(product);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogError(ex, "Failed to create product");
            return null;
        }
    }
}