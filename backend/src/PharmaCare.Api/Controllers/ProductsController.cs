using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Application.Common.Models;
using PharmaCare.Application.Features.Catalog;
using PharmaCare.Domain.Constants;

namespace PharmaCare.Api.Controllers;

/// <summary>Public catalog browsing and back-office product management.</summary>
[ApiVersion("1.0")]
public sealed class ProductsController(IProductService productService) : ApiControllerBase
{
    /// <summary>Searches the catalog with the filters used by the shop page.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductDto>>> Search(
        [FromQuery] ProductQuery query,
        CancellationToken cancellationToken) =>
        Ok(await productService.SearchAsync(query, cancellationToken));

    /// <summary>Distinct brand names, for the "filter by reference" list.</summary>
    [HttpGet("brands")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> Brands(CancellationToken cancellationToken) =>
        Ok(await productService.GetBrandsAsync(cancellationToken));

    /// <summary>Fetches a single product by its URL slug.</summary>
    [HttpGet("{slug}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetBySlug(string slug, CancellationToken cancellationToken) =>
        Ok(await productService.GetBySlugAsync(slug, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProductDto>> Create(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await productService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetBySlug), new { slug = product.Slug, version = "1.0" }, product);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductDto>> Update(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken) =>
        Ok(await productService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
