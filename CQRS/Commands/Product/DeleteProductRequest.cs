using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using p48_lessons_asp.Data;

namespace p48_lessons_asp.CQRS.Commands.Product;

public class DeleteProductRequest : IRequest<bool>
{
    public Guid ProductId { get; set; }
    public bool IsHardDelete { get; set; } = false;
}

public class DeleteProductValidator : AbstractValidator<DeleteProductRequest>
{
    public DeleteProductValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty().WithMessage("ProductId is required");
    }
}