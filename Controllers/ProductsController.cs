using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using p48_lessons_asp.CQRS.Commands.Product;
using p48_lessons_asp.CQRS.Queries.ProductRequests;
using p48_lessons_asp.Extensions;
using p48_lessons_asp.Models;

namespace p48_lessons_asp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ProductsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts()
        {
            var products = await _mediator.Send(new GetProductsRequest());

            if (products == null || products.Count == 0)
            {
                return new ObjectResult(new ResponseModel<object>
                {
                    StatusCode = 404,
                    Message = "Products not found"
                })
                { StatusCode = 404 };
            }

            return new ObjectResult(new ResponseModel<List<DTO.Product.ProductDto>>
            {
                StatusCode = 200,
                Message = "Ok",
                Data = products
            })
            { StatusCode = 200 };
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest model)
        {
            var validationResult = HttpContext.RequestServices
                .GetRequiredService<IValidator<CreateProductRequest>>()
                .GetErrors(model);

            if (validationResult != null)
            {
                return new ObjectResult(validationResult) { StatusCode = 400 };
            }

            var result = await _mediator.Send(model);

            if (result == null)
            {
                return new ObjectResult(new
                {
                    StatusCode = 503,
                    Message = "Service unavailable"
                })
                { StatusCode = 503 };
            }

            return new ObjectResult(new
            {
                StatusCode = 201,
                Message = "Created",
                Data = result
            })
            { StatusCode = 201 };
        }

        [HttpPost("product-image")]
        public async Task<IActionResult> CreateProductImage([FromForm] CreateProductImageRequest model)
        {
            var validationResult = HttpContext.RequestServices
                .GetRequiredService<IValidator<CreateProductImageRequest>>()
                .GetErrors(model);

            if (validationResult != null)
            {
                return new ObjectResult(validationResult) { StatusCode = 400 };
            }

            var result = await _mediator.Send(model);

            if (result == null)
            {
                return new ObjectResult(new
                {
                    StatusCode = 404,
                    Message = "Product not found or image not saved"
                })
                { StatusCode = 404 };
            }

            return new ObjectResult(new
            {
                StatusCode = 201,
                Message = "Created",
                Data = result
            })
            { StatusCode = 201 };
        }

        [HttpDelete("{id}/soft")]
        public async Task<IActionResult> SoftDelete(Guid id)
        {
            var result = await _mediator.Send(new DeleteProductRequest { ProductId = id, IsHardDelete = false });

            if (!result)
            {
                return new ObjectResult(new { StatusCode = 404, Message = "Product not found" }) { StatusCode = 404 };
            }

            return new ObjectResult(new { StatusCode = 200, Message = "Product soft deleted" }) { StatusCode = 200 };
        }

        [HttpDelete("{id}/hard")]
        public async Task<IActionResult> HardDelete(Guid id)
        {
            var result = await _mediator.Send(new DeleteProductRequest { ProductId = id, IsHardDelete = true });

            if (!result)
            {
                return new ObjectResult(new { StatusCode = 404, Message = "Product not found" }) { StatusCode = 404 };
            }

            return new ObjectResult(new { StatusCode = 200, Message = "Product deleted permanently" }) { StatusCode = 200 };
        }
    }
}