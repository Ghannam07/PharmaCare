using FluentAssertions;
using PharmaCare.Application.Common;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Enums;
using PharmaCare.Domain.Exceptions;
using PharmaCare.Domain.Services;
using Xunit;

namespace PharmaCare.Tests.Unit;

public sealed class ProductStockTests
{
    [Fact]
    public void DecreaseStock_ReducesQuantity()
    {
        var product = NewProduct(stock: 5);

        product.DecreaseStock(3);

        product.StockQuantity.Should().Be(2);
        product.IsInStock.Should().BeTrue();
    }

    [Fact]
    public void DecreaseStock_Throws_WhenNotEnoughInventory()
    {
        var product = NewProduct(stock: 1);

        var act = () => product.DecreaseStock(2);

        act.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void EffectivePrice_PrefersSalePrice()
    {
        var product = NewProduct(stock: 1);
        product.Price = 20m;
        product.SalePrice = 12.5m;

        product.EffectivePrice.Should().Be(12.5m);
    }

    private static Product NewProduct(int stock) => new()
    {
        Name = "Paracetamol",
        Slug = "paracetamol",
        Price = 10m,
        StockQuantity = stock,
    };
}

public sealed class OrderStatusTests
{
    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Paid)]
    [InlineData(OrderStatus.Paid, OrderStatus.Processing)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    public void TransitionTo_AllowsForwardMoves(OrderStatus from, OrderStatus to)
    {
        var order = NewOrder(from);

        order.TransitionTo(to);

        order.Status.Should().Be(to);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Paid)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped)]
    public void TransitionTo_RejectsInvalidMoves(OrderStatus from, OrderStatus to)
    {
        var order = NewOrder(from);

        var act = () => order.TransitionTo(to);

        act.Should().Throw<BusinessRuleException>();
        order.Status.Should().Be(from);
    }

    private static Order NewOrder(OrderStatus status) => new()
    {
        OrderNumber = "PC-20240101-0001",
        Status = status,
        ShippingAddress = new Address
        {
            FirstName = "Baker",
            LastName = "Ghannam",
            Street = "1 Main St",
            City = "Cairo",
            Country = "Egypt",
            Email = "baker@example.com",
            Phone = "0100000000",
        },
    };
}

public sealed class CouponTests
{
    [Fact]
    public void CalculateDiscount_AppliesPercentage()
    {
        var coupon = new Coupon { Code = "WELCOME10", DiscountType = DiscountType.Percentage, Value = 10m };

        coupon.CalculateDiscount(200m).Should().Be(20m);
    }

    [Fact]
    public void CalculateDiscount_NeverExceedsSubtotal()
    {
        var coupon = new Coupon { Code = "BIG", DiscountType = DiscountType.FixedAmount, Value = 500m };

        coupon.CalculateDiscount(120m).Should().Be(120m);
    }

    [Fact]
    public void CanBeRedeemed_RejectsExpiredCoupon()
    {
        var now = DateTimeOffset.UtcNow;
        var coupon = new Coupon
        {
            Code = "OLD",
            DiscountType = DiscountType.Percentage,
            Value = 5m,
            ExpiresAtUtc = now.AddDays(-1),
        };

        coupon.CanBeRedeemed(100m, now).Should().BeFalse();
    }

    [Fact]
    public void CanBeRedeemed_RejectsBelowMinimumOrder()
    {
        var now = DateTimeOffset.UtcNow;
        var coupon = new Coupon
        {
            Code = "SHIPFREE",
            DiscountType = DiscountType.FixedAmount,
            Value = 5m,
            MinimumOrderAmount = 50m,
        };

        coupon.CanBeRedeemed(20m, now).Should().BeFalse();
        coupon.CanBeRedeemed(80m, now).Should().BeTrue();
    }
}

public sealed class HealthMetricsCalculatorTests
{
    [Fact]
    public void CalculateBmi_MatchesTheFormulaUsedOnTheSite() =>
        HealthMetricsCalculator.CalculateBmi(weightKg: 75, heightCm: 180).Should().Be(23.1m);

    [Theory]
    [InlineData(45, 170, "Underweight")]
    [InlineData(65, 170, "Normal weight")]
    [InlineData(80, 170, "Overweight")]
    [InlineData(100, 170, "Obese")]
    public void ClassifyBmi_ClassifiesRanges(decimal weightKg, decimal heightCm, string expected) =>
        HealthMetricsCalculator.ClassifyBmi(HealthMetricsCalculator.CalculateBmi(weightKg, heightCm))
            .Should().Be(expected);

    [Fact]
    public void CalculateIdealWeightKg_UsesDevineFormula()
    {
        HealthMetricsCalculator.CalculateIdealWeightKg(Gender.Male, 180).Should().Be(75.0m);
        HealthMetricsCalculator.CalculateIdealWeightKg(Gender.Female, 180).Should().Be(70.5m);
    }

    [Fact]
    public void CalculateBmi_RejectsNonPositiveHeight()
    {
        var act = () => HealthMetricsCalculator.CalculateBmi(70, 0);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}

public sealed class SlugTests
{
    [Theory]
    [InlineData("Vitamin C 1000mg", "vitamin-c-1000mg")]
    [InlineData("  Pain & Fever  ", "pain-fever")]
    [InlineData("Café Médical", "cafe-medical")]
    public void From_ProducesUrlSafeSlug(string input, string expected) =>
        Slug.From(input).Should().Be(expected);
}
