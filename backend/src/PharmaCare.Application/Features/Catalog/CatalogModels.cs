using System.Linq.Expressions;
using PharmaCare.Application.Common.Models;
using PharmaCare.Domain.Entities;

namespace PharmaCare.Application.Features.Catalog;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? Brand,
    decimal Price,
    decimal? SalePrice,
    decimal EffectivePrice,
    bool IsOnSale,
    int StockQuantity,
    bool IsInStock,
    bool RequiresPrescription,
    bool IsFeatured,
    string? ImageUrl,
    Guid CategoryId,
    string? CategoryName);

public sealed record CategoryDto(Guid Id, string Name, string Slug, string? Description, int ProductCount);

public enum ProductSortOrder
{
    Newest = 0,
    NameAscending = 1,
    PriceAscending = 2,
    PriceDescending = 3,
}

/// <summary>Filters backing the shop page (search box, price slider, brand and category filters).</summary>
public sealed record ProductQuery : PaginationQuery
{
    public string? Search { get; init; }

    public string? CategorySlug { get; init; }

    public string? Brand { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public bool? InStockOnly { get; init; }

    public bool? FeaturedOnly { get; init; }

    public bool? RequiresPrescription { get; init; }

    public ProductSortOrder SortBy { get; init; } = ProductSortOrder.Newest;
}

public sealed record CreateProductRequest(
    string Name,
    string? Description,
    string? Brand,
    decimal Price,
    decimal? SalePrice,
    int StockQuantity,
    bool RequiresPrescription,
    bool IsFeatured,
    string? ImageUrl,
    Guid CategoryId);

public sealed record UpdateProductRequest(
    string Name,
    string? Description,
    string? Brand,
    decimal Price,
    decimal? SalePrice,
    int StockQuantity,
    bool RequiresPrescription,
    bool IsFeatured,
    bool IsActive,
    string? ImageUrl,
    Guid CategoryId);

public sealed record UpsertCategoryRequest(string Name, string? Description);

public static class CatalogMappings
{
    /// <summary>Server-side projection so product queries never materialise full entities.</summary>
    public static readonly Expression<Func<Product, ProductDto>> ProductProjection = product => new ProductDto(
        product.Id,
        product.Name,
        product.Slug,
        product.Description,
        product.Brand,
        product.Price,
        product.SalePrice,
        product.SalePrice ?? product.Price,
        product.SalePrice != null,
        product.StockQuantity,
        product.StockQuantity > 0,
        product.RequiresPrescription,
        product.IsFeatured,
        product.ImageUrl,
        product.CategoryId,
        product.Category!.Name);

    public static ProductDto ToDto(this Product product) => new(
        product.Id,
        product.Name,
        product.Slug,
        product.Description,
        product.Brand,
        product.Price,
        product.SalePrice,
        product.EffectivePrice,
        product.SalePrice is not null,
        product.StockQuantity,
        product.IsInStock,
        product.RequiresPrescription,
        product.IsFeatured,
        product.ImageUrl,
        product.CategoryId,
        product.Category?.Name);

    public static CategoryDto ToDto(this Category category) => new(
        category.Id,
        category.Name,
        category.Slug,
        category.Description,
        category.Products.Count);
}
