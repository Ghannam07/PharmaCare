using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Application.Common.Models;
using PharmaCare.Application.Features.Orders;
using PharmaCare.Domain.Constants;

namespace PharmaCare.Api.Controllers;

[ApiVersion("1.0")]
[Authorize]
public sealed class OrdersController(IOrderService orderService) : ApiControllerBase
{
    /// <summary>Converts the caller's cart into an order.</summary>
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDto>> Checkout(
        CheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var order = await orderService.CheckoutAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id, version = "1.0" }, order);
    }

    /// <summary>Order history for the signed-in customer.</summary>
    [HttpGet("mine")]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetMine(
        [FromQuery] OrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await orderService.GetMyOrdersAsync(query, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<OrderDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await orderService.GetByIdAsync(id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderDto>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Ok(await orderService.CancelMyOrderAsync(id, cancellationToken));

    /// <summary>All orders across customers (back office).</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetAll(
        [FromQuery] OrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await orderService.GetAllAsync(query, cancellationToken));

    /// <summary>Advances an order through its lifecycle; cancelling or refunding restocks the items.</summary>
    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDto>> UpdateStatus(
        Guid id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await orderService.UpdateStatusAsync(id, request, cancellationToken));
}
