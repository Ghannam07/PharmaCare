using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Domain.Enums;

namespace PharmaCare.Application.Features.Admin;

public sealed record DashboardStatsDto(
    decimal SalesThisMonth,
    decimal SalesLastMonth,
    decimal SalesChangePercent,
    int OrdersToday,
    int OrdersYesterday,
    int PendingOrders,
    int CustomerCount,
    int LowStockProductCount,
    int UnhandledContactMessages,
    IReadOnlyList<TopProductDto> TopProducts);

public sealed record TopProductDto(Guid? ProductId, string ProductName, int UnitsSold, decimal Revenue);

public interface IDashboardService
{
    Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
}

public sealed class DashboardService(IApplicationDbContext context, IDateTimeProvider clock) : IDashboardService
{
    /// <summary>Orders in these states are excluded from revenue figures.</summary>
    private static readonly OrderStatus[] NonRevenueStatuses = [OrderStatus.Cancelled, OrderStatus.Refunded];

    private const int LowStockThreshold = 10;

    public async Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var yesterday = today.AddDays(-1);
        var monthStart = new DateTimeOffset(new DateTime(now.Year, now.Month, 1), TimeSpan.Zero);
        var previousMonthStart = monthStart.AddMonths(-1);

        var revenueOrders = context.Orders.AsNoTracking()
            .Where(order => !NonRevenueStatuses.Contains(order.Status));

        var salesThisMonth = await revenueOrders
            .Where(order => order.CreatedAtUtc >= monthStart)
            .SumAsync(order => (decimal?)order.Total, cancellationToken) ?? 0m;

        var salesLastMonth = await revenueOrders
            .Where(order => order.CreatedAtUtc >= previousMonthStart && order.CreatedAtUtc < monthStart)
            .SumAsync(order => (decimal?)order.Total, cancellationToken) ?? 0m;

        var ordersToday = await context.Orders
            .AsNoTracking()
            .CountAsync(order => order.CreatedAtUtc >= today, cancellationToken);

        var ordersYesterday = await context.Orders
            .AsNoTracking()
            .CountAsync(order => order.CreatedAtUtc >= yesterday && order.CreatedAtUtc < today, cancellationToken);

        var pendingOrders = await context.Orders
            .AsNoTracking()
            .CountAsync(order => order.Status == OrderStatus.Pending, cancellationToken);

        var customerCount = await context.Users.AsNoTracking().CountAsync(cancellationToken);

        var lowStock = await context.Products
            .AsNoTracking()
            .CountAsync(product => product.IsActive && product.StockQuantity <= LowStockThreshold, cancellationToken);

        var unhandledMessages = await context.ContactMessages
            .AsNoTracking()
            .CountAsync(message => !message.IsHandled, cancellationToken);

        var soldThisMonth = await context.OrderItems
            .AsNoTracking()
            .Where(item => item.Order!.CreatedAtUtc >= monthStart
                && !NonRevenueStatuses.Contains(item.Order!.Status))
            .Select(item => new { item.ProductId, item.ProductName, item.Quantity, item.UnitPrice })
            .ToListAsync(cancellationToken);

        var topProducts = soldThisMonth
            .GroupBy(item => new { item.ProductId, item.ProductName })
            .Select(group => new TopProductDto(
                group.Key.ProductId,
                group.Key.ProductName,
                group.Sum(item => item.Quantity),
                group.Sum(item => item.UnitPrice * item.Quantity)))
            .OrderByDescending(product => product.Revenue)
            .Take(5)
            .ToList();

        return new DashboardStatsDto(
            salesThisMonth,
            salesLastMonth,
            CalculateChangePercent(salesLastMonth, salesThisMonth),
            ordersToday,
            ordersYesterday,
            pendingOrders,
            customerCount,
            lowStock,
            unhandledMessages,
            topProducts);
    }

    private static decimal CalculateChangePercent(decimal previous, decimal current)
    {
        if (previous == 0m)
        {
            return current == 0m ? 0m : 100m;
        }

        return Math.Round((current - previous) / previous * 100m, 1, MidpointRounding.AwayFromZero);
    }
}
