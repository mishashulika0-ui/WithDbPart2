using MediatR;
using p48_lessons_asp.DTO.Product;

namespace p48_lessons_asp.CQRS.Queries.ProductRequests;

public class GetProductsRequest : IRequest<List<ProductDto>>
{
}