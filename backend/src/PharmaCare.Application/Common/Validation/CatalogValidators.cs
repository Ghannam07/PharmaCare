using FluentValidation;
using PharmaCare.Application.Features.Catalog;

namespace PharmaCare.Application.Common.Validation;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Description).MaximumLength(4000);
        RuleFor(request => request.Brand).MaximumLength(120);
        RuleFor(request => request.Price).GreaterThan(0);
        RuleFor(request => request.StockQuantity).GreaterThanOrEqualTo(0);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.SalePrice)
            .GreaterThan(0)
            .LessThan(request => request.Price)
            .When(request => request.SalePrice.HasValue)
            .WithMessage("Sale price must be lower than the regular price.");
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Description).MaximumLength(4000);
        RuleFor(request => request.Brand).MaximumLength(120);
        RuleFor(request => request.Price).GreaterThan(0);
        RuleFor(request => request.StockQuantity).GreaterThanOrEqualTo(0);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.SalePrice)
            .GreaterThan(0)
            .LessThan(request => request.Price)
            .When(request => request.SalePrice.HasValue)
            .WithMessage("Sale price must be lower than the regular price.");
    }
}

public sealed class UpsertCategoryRequestValidator : AbstractValidator<UpsertCategoryRequest>
{
    public UpsertCategoryRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(120);
        RuleFor(request => request.Description).MaximumLength(1000);
    }
}
