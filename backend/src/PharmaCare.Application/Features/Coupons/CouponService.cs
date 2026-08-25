using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Enums;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Application.Features.Coupons;

public sealed record CouponDto(
    Guid Id,
    string Code,
    DiscountType DiscountType,
    decimal Value,
    decimal MinimumOrderAmount,
    DateTimeOffset? ExpiresAtUtc,
    int? MaxRedemptions,
    int TimesRedeemed,
    bool IsActive);

public sealed record UpsertCouponRequest(
    string Code,
    DiscountType DiscountType,
    decimal Value,
    decimal MinimumOrderAmount,
    DateTimeOffset? ExpiresAtUtc,
    int? MaxRedemptions,
    bool IsActive);

public sealed record CouponPreviewDto(string Code, bool IsValid, decimal DiscountAmount, string? Reason);

public interface ICouponService
{
    Task<IReadOnlyList<CouponDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<CouponDto> CreateAsync(UpsertCouponRequest request, CancellationToken cancellationToken = default);

    Task<CouponDto> UpdateAsync(Guid id, UpsertCouponRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Checks a coupon against a subtotal without redeeming it (used by the checkout page).</summary>
    Task<CouponPreviewDto> PreviewAsync(string code, decimal subtotal, CancellationToken cancellationToken = default);
}

public sealed class CouponService(IApplicationDbContext context, IDateTimeProvider clock) : ICouponService
{
    public async Task<IReadOnlyList<CouponDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var coupons = await context.Coupons
            .AsNoTracking()
            .OrderBy(coupon => coupon.Code)
            .ToListAsync(cancellationToken);

        return coupons.Select(ToDto).ToList();
    }

    public async Task<CouponDto> CreateAsync(
        UpsertCouponRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = Normalize(request.Code);
        if (await context.Coupons.AnyAsync(coupon => coupon.Code == code, cancellationToken))
        {
            throw new ConflictException($"Coupon '{code}' already exists.");
        }

        var coupon = new Coupon
        {
            Code = code,
            DiscountType = request.DiscountType,
            Value = request.Value,
            MinimumOrderAmount = request.MinimumOrderAmount,
            ExpiresAtUtc = request.ExpiresAtUtc,
            MaxRedemptions = request.MaxRedemptions,
            IsActive = request.IsActive,
        };

        context.Coupons.Add(coupon);
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(coupon);
    }

    public async Task<CouponDto> UpdateAsync(
        Guid id,
        UpsertCouponRequest request,
        CancellationToken cancellationToken = default)
    {
        var coupon = await context.Coupons.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Coupon), id);

        coupon.Code = Normalize(request.Code);
        coupon.DiscountType = request.DiscountType;
        coupon.Value = request.Value;
        coupon.MinimumOrderAmount = request.MinimumOrderAmount;
        coupon.ExpiresAtUtc = request.ExpiresAtUtc;
        coupon.MaxRedemptions = request.MaxRedemptions;
        coupon.IsActive = request.IsActive;

        await context.SaveChangesAsync(cancellationToken);

        return ToDto(coupon);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await context.Coupons.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Coupon), id);

        context.Coupons.Remove(coupon);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<CouponPreviewDto> PreviewAsync(
        string code,
        decimal subtotal,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(code);
        var coupon = await context.Coupons
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Code == normalized, cancellationToken);

        if (coupon is null)
        {
            return new CouponPreviewDto(normalized, false, 0m, "Coupon not found.");
        }

        if (!coupon.CanBeRedeemed(subtotal, clock.UtcNow))
        {
            var reason = coupon.MinimumOrderAmount > subtotal
                ? $"Requires a minimum order of {coupon.MinimumOrderAmount:0.00}."
                : "Coupon is expired or fully redeemed.";

            return new CouponPreviewDto(normalized, false, 0m, reason);
        }

        return new CouponPreviewDto(normalized, true, coupon.CalculateDiscount(subtotal), null);
    }

    private static string Normalize(string code) => code.Trim().ToUpperInvariant();

    private static CouponDto ToDto(Coupon coupon) => new(
        coupon.Id,
        coupon.Code,
        coupon.DiscountType,
        coupon.Value,
        coupon.MinimumOrderAmount,
        coupon.ExpiresAtUtc,
        coupon.MaxRedemptions,
        coupon.TimesRedeemed,
        coupon.IsActive);
}
