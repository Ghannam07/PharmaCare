using PharmaCare.Domain.Common;
using PharmaCare.Domain.Enums;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Domain.Entities;

public class Order : AuditableEntity
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Paid, OrderStatus.Processing, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Processing, OrderStatus.Cancelled, OrderStatus.Refunded],
        [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [OrderStatus.Refunded],
        [OrderStatus.Cancelled] = [],
        [OrderStatus.Refunded] = [],
    };

    /// <summary>Human friendly reference shown to the customer, e.g. PC-20250412-0007.</summary>
    public required string OrderNumber { get; set; }

    public Guid UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public PaymentMethod PaymentMethod { get; set; }

    public required Address ShippingAddress { get; set; }

    public Address? BillingAddress { get; set; }

    public string? Notes { get; set; }

    public string? CouponCode { get; set; }

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal ShippingFee { get; set; }

    public decimal Total { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public bool CanTransitionTo(OrderStatus next) =>
        AllowedTransitions.TryGetValue(Status, out var allowed) && allowed.Contains(next);

    /// <exception cref="BusinessRuleException">The transition is not part of the order lifecycle.</exception>
    public void TransitionTo(OrderStatus next)
    {
        if (!CanTransitionTo(next))
        {
            throw new BusinessRuleException($"An order cannot move from {Status} to {next}.");
        }

        Status = next;
    }
}

public class OrderItem : AuditableEntity
{
    public Guid OrderId { get; set; }

    public Order? Order { get; set; }

    /// <summary>Null once the referenced product has been removed from the catalog.</summary>
    public Guid? ProductId { get; set; }

    public Product? Product { get; set; }

    /// <summary>Product name captured at purchase time so history survives catalog edits.</summary>
    public required string ProductName { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
