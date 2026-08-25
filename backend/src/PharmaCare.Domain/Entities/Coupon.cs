using PharmaCare.Domain.Common;
using PharmaCare.Domain.Enums;

namespace PharmaCare.Domain.Entities;

public class Coupon : AuditableEntity
{
    public required string Code { get; set; }

    public DiscountType DiscountType { get; set; }

    /// <summary>Percentage (0-100) or fixed amount, depending on <see cref="DiscountType"/>.</summary>
    public decimal Value { get; set; }

    public decimal MinimumOrderAmount { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public int? MaxRedemptions { get; set; }

    public int TimesRedeemed { get; set; }

    public bool IsActive { get; set; } = true;

    public bool CanBeRedeemed(decimal orderSubtotal, DateTimeOffset now) =>
        IsActive
        && orderSubtotal >= MinimumOrderAmount
        && (ExpiresAtUtc is null || ExpiresAtUtc > now)
        && (MaxRedemptions is null || TimesRedeemed < MaxRedemptions);

    /// <summary>Discount amount for the given subtotal, never exceeding the subtotal itself.</summary>
    public decimal CalculateDiscount(decimal orderSubtotal)
    {
        var discount = DiscountType switch
        {
            DiscountType.Percentage => orderSubtotal * (Value / 100m),
            DiscountType.FixedAmount => Value,
            _ => 0m,
        };

        return Math.Round(Math.Clamp(discount, 0m, orderSubtotal), 2, MidpointRounding.AwayFromZero);
    }
}
