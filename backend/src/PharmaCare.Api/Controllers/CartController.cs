using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Application.Features.Carts;

namespace PharmaCare.Api.Controllers;

/// <summary>The signed-in customer's shopping cart.</summary>
[ApiVersion("1.0")]
[Authorize]
public sealed class CartController(ICartService cartService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken) =>
        Ok(await cartService.GetAsync(cancellationToken));

    [HttpPost("items")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CartDto>> AddItem(
        AddCartItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await cartService.AddItemAsync(request, cancellationToken));

    /// <summary>Sets the quantity of a cart line; a quantity of zero removes it.</summary>
    [HttpPut("items/{itemId:guid}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> UpdateItem(
        Guid itemId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await cartService.UpdateItemAsync(itemId, request, cancellationToken));

    [HttpDelete("items/{itemId:guid}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> RemoveItem(Guid itemId, CancellationToken cancellationToken) =>
        Ok(await cartService.RemoveItemAsync(itemId, cancellationToken));

    [HttpDelete]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartDto>> Clear(CancellationToken cancellationToken) =>
        Ok(await cartService.ClearAsync(cancellationToken));
}
