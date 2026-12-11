using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using p48_lessons_asp.CQRS.Commands.Product;
using p48_lessons_asp.Data;
using p48_lessons_asp.DTO.Product;
using p48_lessons_asp.Services.StorageService;

namespace p48_lessons_asp.CQRS.Handlers.Command.Product;

public class CreateProductImageHandler : IRequestHandler<CreateProductImageRequest, ProductImageDto?>
{
    private readonly DataContext _db;
    private readonly IMapper _mapper;
    private readonly IStorageService _storageService;
    private readonly ILogger<CreateProductImageHandler> _logger;

    public CreateProductImageHandler(DataContext db, IMapper mapper, IStorageService storageService, ILogger<CreateProductImageHandler> logger)
    {
        _db = db;
        _mapper = mapper;
        _storageService = storageService;
        _logger = logger;
    }

    public async Task<ProductImageDto?> Handle(CreateProductImageRequest request, CancellationToken cancellationToken)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == request.ProductId && p.DeletedAt == null, cancellationToken);

        if (product == null) return null;

        var imageUrl = await _storageService.SaveFileAsync(nameof(Product), product.Name, request.Image);
        if (string.IsNullOrEmpty(imageUrl)) return null;

        var productImage = new Data.Entity.ProductImage
        {
            Url = imageUrl,
            ProductId = product.Id,
            Order = 0
        };

        try
        {
            _db.ProductImages.Add(productImage);
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Product image created: {id}", productImage.Id);
            return _mapper.Map<ProductImageDto>(productImage);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogError(ex, "Failed to save product image");
            return null;
        }
    }
}