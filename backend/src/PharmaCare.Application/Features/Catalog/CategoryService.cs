using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Application.Features.Catalog;

public sealed class CategoryService(IApplicationDbContext context) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new CategoryDto(
                category.Id,
                category.Name,
                category.Slug,
                category.Description,
                category.Products.Count(product => product.IsActive)))
            .ToListAsync(cancellationToken);

    public async Task<CategoryDto> CreateAsync(
        UpsertCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var slug = Slug.From(request.Name);
        if (await context.Categories.AnyAsync(category => category.Slug == slug, cancellationToken))
        {
            throw new ConflictException($"A category with the slug '{slug}' already exists.");
        }

        var category = new Category
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description,
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }

    public async Task<CategoryDto> UpdateAsync(
        Guid id,
        UpsertCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await context.Categories.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        category.Name = request.Name.Trim();
        category.Slug = Slug.From(request.Name);
        category.Description = request.Description;

        await context.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await context.Categories
            .Include(entity => entity.Products)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        if (category.Products.Count > 0)
        {
            throw new ConflictException(
                $"Category '{category.Name}' still has {category.Products.Count} product(s) and cannot be deleted.");
        }

        category.IsDeleted = true;
        await context.SaveChangesAsync(cancellationToken);
    }
}
