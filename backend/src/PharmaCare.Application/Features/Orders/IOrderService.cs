using PharmaCare.Application.Common.Models;

namespace PharmaCare.Application.Features.Orders;

public interface IOrderService
{
    /// <summary>Turns the caller's cart into an order, reserving stock and applying any coupon.</summary>
    Task<OrderDto> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(OrderQuery query, CancellationToken cancellationToken = default);

    Task<OrderDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<OrderSummaryDto>> GetAllAsync(OrderQuery query, CancellationToken cancellationToken = default);

    Task<OrderDto> UpdateStatusAsync(Guid id, UpdateOrderStatusRequest request, CancellationToken cancellationToken = default);

    Task<OrderDto> CancelMyOrderAsync(Guid id, CancellationToken cancellationToken = default);
}
