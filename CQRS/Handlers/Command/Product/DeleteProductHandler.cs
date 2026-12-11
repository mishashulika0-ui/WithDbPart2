using MediatR;
using Microsoft.EntityFrameworkCore;
using p48_lessons_asp.CQRS.Commands.Product;
using p48_lessons_asp.Data;

namespace p48_lessons_asp.CQRS.Handlers.Command.Product;

public class DeleteProductHandler : IRequestHandler<DeleteProductRequest, bool>
{
    private readonly DataContext _db;
    private readonly ILogger<DeleteProductHandler> _logger;

    public DeleteProductHandler(DataContext db, ILogger<DeleteProductHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteProductRequest request, CancellationToken cancellationToken)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == request.ProductId && p.DeletedAt == null, cancellationToken);

        if (product == null) return false;

        if (request.IsHardDelete)
        {
            _db.Products.Remove(product);
        }
        else
        {
            product.DeletedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Product {id} deleted. Hard: {hard}", product.Id, request.IsHardDelete);
        return true;
    }
}