using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Application.Common.Models;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Application.Features.Catalog;

public sealed class ProductService(IApplicationDbContext context) : IProductService
{
    public async Task<PagedResult<ProductDto>> SearchAsync(
        ProductQuery query,
        CancellationToken cancellationToken = default)
    {
        var products = context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Where(product => product.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            products = products.Where(product =>
                EF.Functions.Like(product.Name, $"%{term}%")
                || (product.Brand != null && EF.Functions.Like(product.Brand, $"%{term}%"))
                || (product.Description != null && EF.Functions.Like(product.Description, $"%{term}%")));
        }

        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
        {
            products = products.Where(product => product.Category!.Slug == query.CategorySlug);
        }

        if (!string.IsNullOrWhiteSpace(query.Brand))
        {
            products = products.Where(product => product.Brand == query.Brand);
        }

        if (query.MinPrice is { } minPrice)
        {
            products = products.Where(product => (product.SalePrice ?? product.Price) >= minPrice);
        }

        if (query.MaxPrice is { } maxPrice)
        {
            products = products.Where(product => (product.SalePrice ?? product.Price) <= maxPrice);
        }

        if (query.InStockOnly == true)
        {
            products = products.Where(product => product.StockQuantity > 0);
        }

        if (query.FeaturedOnly == true)
        {
            products = products.Where(product => product.IsFeatured);
        }

        if (query.RequiresPrescription is { } requiresPrescription)
        {
            products = products.Where(product => product.RequiresPrescription == requiresPrescription);
        }

        products = query.SortBy switch
        {
            ProductSortOrder.NameAscending => products.OrderBy(product => product.Name),
            ProductSortOrder.PriceAscending => products.OrderBy(product => product.SalePrice ?? product.Price),
            ProductSortOrder.PriceDescending => products.OrderByDescending(product => product.SalePrice ?? product.Price),
            _ => products.OrderByDescending(product => product.CreatedAtUtc),
        };

        return await products
            .Select(CatalogMappings.ProductProjection)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<ProductDto> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var product = await context.Products
            .AsNoTracking()
            .Include(entity => entity.Category)
            .FirstOrDefaultAsync(entity => entity.Slug == slug && entity.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), slug);

        return product.ToDto();
    }

    public async Task<ProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await context.Products
            .AsNoTracking()
            .Include(entity => entity.Category)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        return product.ToDto();
    }

    public async Task<IReadOnlyList<string>> GetBrandsAsync(CancellationToken cancellationToken = default) =>
        await context.Products
            .AsNoTracking()
            .Where(product => product.IsActive && product.Brand != null)
            .Select(product => product.Brand!)
            .Distinct()
            .OrderBy(brand => brand)
            .ToListAsync(cancellationToken);

    public async Task<ProductDto> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        var product = new Product
        {
            Name = request.Name.Trim(),
            Slug = await GenerateUniqueSlugAsync(request.Name, null, cancellationToken),
            Description = request.Description,
            Brand = request.Brand,
            Price = request.Price,
            SalePrice = request.SalePrice,
            StockQuantity = request.StockQuantity,
            RequiresPrescription = request.RequiresPrescription,
            IsFeatured = request.IsFeatured,
            ImageUrl = request.ImageUrl,
            CategoryId = request.CategoryId,
        };

        context.Products.Add(product);
        await context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await context.Products.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        if (!string.Equals(product.Name, request.Name, StringComparison.Ordinal))
        {
            product.Slug = await GenerateUniqueSlugAsync(request.Name, product.Id, cancellationToken);
        }

        product.Name = request.Name.Trim();
        product.Description = request.Description;
        product.Brand = request.Brand;
        product.Price = request.Price;
        product.SalePrice = request.SalePrice;
        product.StockQuantity = request.StockQuantity;
        product.RequiresPrescription = request.RequiresPrescription;
        product.IsFeatured = request.IsFeatured;
        product.IsActive = request.IsActive;
        product.ImageUrl = request.ImageUrl;
        product.CategoryId = request.CategoryId;

        await context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await context.Products.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        // Soft delete keeps historical order lines pointing at a valid product row.
        product.IsDeleted = true;
        product.IsActive = false;

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var exists = await context.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException(nameof(Category), categoryId);
        }
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        var baseSlug = Slug.From(name);
        var candidate = baseSlug;
        var suffix = 2;

        while (await context.Products.AnyAsync(
            product => product.Slug == candidate && (excludeId == null || product.Id != excludeId),
            cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }
}
