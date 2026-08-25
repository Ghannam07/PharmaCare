using PharmaCare.Domain.Common;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Domain.Entities;

public class Product : AuditableEntity, ISoftDeletable
{
    public required string Name { get; set; }

    public required string Slug { get; set; }

    public string? Description { get; set; }

    /// <summary>Manufacturer or brand shown on the shop "filter by reference" list.</summary>
    public string? Brand { get; set; }

    /// <summary>Regular unit price in the store currency.</summary>
    public decimal Price { get; set; }

    /// <summary>Optional promotional price; when set it must be lower than <see cref="Price"/>.</summary>
    public decimal? SalePrice { get; set; }

    public int StockQuantity { get; set; }

    /// <summary>Prescription-only medicines cannot be checked out without a prescription reference.</summary>
    public bool RequiresPrescription { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsFeatured { get; set; }

    public Guid CategoryId { get; set; }

    public Category? Category { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAtUtc { get; set; }

    /// <summary>The price actually charged, taking any active promotion into account.</summary>
    public decimal EffectivePrice => SalePrice ?? Price;

    public bool IsInStock => StockQuantity > 0;

    /// <summary>
    /// Reserves <paramref name="quantity"/> units for an order.
    /// </summary>
    /// <exception cref="BusinessRuleException">Not enough stock on hand.</exception>
    public void DecreaseStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (StockQuantity < quantity)
        {
            throw new BusinessRuleException(
                $"Only {StockQuantity} unit(s) of '{Name}' are in stock.");
        }

        StockQuantity -= quantity;
    }

    /// <summary>Returns previously reserved units to stock, e.g. when an order is cancelled.</summary>
    public void IncreaseStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        StockQuantity += quantity;
    }
}
