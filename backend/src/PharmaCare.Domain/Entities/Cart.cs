using PharmaCare.Domain.Common;

namespace PharmaCare.Domain.Entities;

public class Cart : AuditableEntity
{
    public Guid UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();

    public decimal Subtotal => Items.Sum(item => item.LineTotal);
}

public class CartItem : AuditableEntity
{
    public Guid CartId { get; set; }

    public Cart? Cart { get; set; }

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public int Quantity { get; set; }

    /// <summary>Price captured when the item was added, so cart totals stay stable within a session.</summary>
    public decimal UnitPrice { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
