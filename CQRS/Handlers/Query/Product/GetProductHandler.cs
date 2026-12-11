using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using p48_lessons_asp.CQRS.Queries.ProductRequests;
using p48_lessons_asp.Data;
using p48_lessons_asp.DTO.Product;

namespace p48_lessons_asp.CQRS.Handlers.Query.Product;

public class GetProductsHandler : IRequestHandler<GetProductsRequest, List<ProductDto>>
{
    private readonly DataContext _db;
    private readonly IMapper _mapper;

    public GetProductsHandler(DataContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    public async Task<List<ProductDto>> Handle(GetProductsRequest request, CancellationToken cancellationToken)
    {
        var products = await _db.Products
            .Where(p => p.DeletedAt == null)
            .Include(p => p.ProductImages)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ProductDto>>(products);
    }
}