using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Application.Common.Models;
using PharmaCare.Domain.Constants;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Enums;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Application.Features.Orders;

public sealed class OrderService(
    IApplicationDbContext context,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    IOptions<StoreOptions> storeOptions,
    ILogger<OrderService> logger) : IOrderService
{
    private readonly StoreOptions store = storeOptions.Value;

    public async Task<OrderDto> CheckoutAsync(
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();

        var cart = await context.Carts
            .Include(entity => entity.Items)
            .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(entity => entity.UserId == userId, cancellationToken);

        if (cart is null || cart.Items.Count == 0)
        {
            throw new BusinessRuleException("Your cart is empty.");
        }

        await using var transaction = await context.BeginTransactionAsync(cancellationToken);

        var order = new Order
        {
            OrderNumber = await GenerateOrderNumberAsync(cancellationToken),
            UserId = userId,
            PaymentMethod = request.PaymentMethod,
            ShippingAddress = request.ShippingAddress.ToEntity(),
            BillingAddress = request.BillingAddress?.ToEntity(),
            Notes = request.Notes,
        };

        foreach (var item in cart.Items)
        {
            var product = item.Product
                ?? throw new NotFoundException(nameof(Product), item.ProductId);

            if (!product.IsActive)
            {
                throw new BusinessRuleException($"'{product.Name}' is no longer available.");
            }

            product.DecreaseStock(item.Quantity);

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.EffectivePrice,
                Quantity = item.Quantity,
            });
        }

        order.Subtotal = Round(order.Items.Sum(item => item.LineTotal));
        order.DiscountAmount = await ApplyCouponAsync(request.CouponCode, order, cancellationToken);
        order.ShippingFee = CalculateShippingFee(order.Subtotal - order.DiscountAmount);
        order.Total = Round(order.Subtotal - order.DiscountAmount + order.ShippingFee);

        context.Orders.Add(order);
        context.CartItems.RemoveRange(cart.Items);

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Order {OrderNumber} placed by user {UserId} for {Total}",
            order.OrderNumber,
            userId,
            order.Total);

        return order.ToDto();
    }

    public async Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(
        OrderQuery query,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        return await QuerySummariesAsync(query, order => order.UserId == userId, cancellationToken);
    }

    public async Task<PagedResult<OrderSummaryDto>> GetAllAsync(
        OrderQuery query,
        CancellationToken cancellationToken = default) =>
        await QuerySummariesAsync(query, _ => true, cancellationToken);

    public async Task<OrderDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), id);

        EnsureCanAccess(order);

        return order.ToDto();
    }

    public async Task<OrderDto> UpdateStatusAsync(
        Guid id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await LoadTrackedOrderAsync(id, cancellationToken);

        order.TransitionTo(request.Status);

        if (request.Status is OrderStatus.Cancelled or OrderStatus.Refunded)
        {
            await RestockAsync(order, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        return order.ToDto();
    }

    public async Task<OrderDto> CancelMyOrderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await LoadTrackedOrderAsync(id, cancellationToken);
        EnsureCanAccess(order);

        if (order.Status is not (OrderStatus.Pending or OrderStatus.Paid))
        {
            throw new BusinessRuleException(
                $"Order {order.OrderNumber} can no longer be cancelled because it is {order.Status}.");
        }

        order.TransitionTo(OrderStatus.Cancelled);
        await RestockAsync(order, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return order.ToDto();
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private decimal CalculateShippingFee(decimal payableSubtotal) =>
        payableSubtotal >= store.FreeShippingThreshold ? 0m : store.ShippingFee;

    private void EnsureCanAccess(Order order)
    {
        if (currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.Pharmacist))
        {
            return;
        }

        if (order.UserId != currentUser.UserId)
        {
            throw new ForbiddenException("You can only access your own orders.");
        }
    }

    private async Task<Order> LoadTrackedOrderAsync(Guid id, CancellationToken cancellationToken) =>
        await context.Orders
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
        ?? throw new NotFoundException(nameof(Order), id);

    private async Task RestockAsync(Order order, CancellationToken cancellationToken)
    {
        var productIds = order.Items
            .Where(item => item.ProductId.HasValue)
            .Select(item => item.ProductId!.Value)
            .ToList();
        var products = await context.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        foreach (var item in order.Items)
        {
            if (item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var product))
            {
                product.IncreaseStock(item.Quantity);
            }
        }
    }

    private async Task<decimal> ApplyCouponAsync(
        string? couponCode,
        Order order,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(couponCode))
        {
            return 0m;
        }

        var normalized = couponCode.Trim().ToUpperInvariant();
        var coupon = await context.Coupons.FirstOrDefaultAsync(
            entity => entity.Code == normalized,
            cancellationToken)
            ?? throw new NotFoundException(nameof(Coupon), normalized);

        if (!coupon.CanBeRedeemed(order.Subtotal, clock.UtcNow))
        {
            throw new BusinessRuleException($"Coupon '{normalized}' cannot be applied to this order.");
        }

        coupon.TimesRedeemed++;
        order.CouponCode = normalized;

        return coupon.CalculateDiscount(order.Subtotal);
    }

    private async Task<PagedResult<OrderSummaryDto>> QuerySummariesAsync(
        OrderQuery query,
        System.Linq.Expressions.Expression<Func<Order, bool>> scope,
        CancellationToken cancellationToken)
    {
        var orders = context.Orders.AsNoTracking().Where(scope);

        if (query.Status is { } status)
        {
            orders = orders.Where(order => order.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            orders = orders.Where(order =>
                EF.Functions.Like(order.OrderNumber, $"%{term}%")
                || EF.Functions.Like(order.ShippingAddress.Email, $"%{term}%")
                || EF.Functions.Like(order.ShippingAddress.LastName, $"%{term}%"));
        }

        return await orders
            .OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.OrderNumber,
                order.Status,
                order.Total,
                order.Items.Sum(item => item.Quantity),
                order.ShippingAddress.FirstName + " " + order.ShippingAddress.LastName,
                order.CreatedAtUtc))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    private async Task<string> GenerateOrderNumberAsync(CancellationToken cancellationToken)
    {
        var today = clock.UtcNow.UtcDateTime.Date;
        var tomorrow = today.AddDays(1);

        var sequence = await context.Orders.CountAsync(
            order => order.CreatedAtUtc >= today && order.CreatedAtUtc < tomorrow,
            cancellationToken);

        return $"PC-{today:yyyyMMdd}-{sequence + 1:D4}";
    }
}

/// <summary>Store-wide commercial settings bound from the "Store" configuration section.</summary>
public sealed class StoreOptions
{
    public const string SectionName = "Store";

    public decimal ShippingFee { get; set; } = 5m;

    public decimal FreeShippingThreshold { get; set; } = 100m;

    public string Currency { get; set; } = "USD";
}
