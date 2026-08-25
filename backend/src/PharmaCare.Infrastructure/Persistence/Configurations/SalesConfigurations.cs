using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaCare.Domain.Entities;

namespace PharmaCare.Infrastructure.Persistence.Configurations;

public sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.HasIndex(cart => cart.UserId).IsUnique();

        builder.HasOne(cart => cart.User)
            .WithMany()
            .HasForeignKey(cart => cart.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(cart => cart.Items)
            .WithOne(item => item.Cart)
            .HasForeignKey(item => item.CartId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.CartId, item.ProductId }).IsUnique();

        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Mirrors the soft-delete filter on Product so a retired product also leaves the cart.
        builder.HasQueryFilter(item => !item.Product!.IsDeleted);
    }
}

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(order => order.OrderNumber).IsRequired().HasMaxLength(30);
        builder.Property(order => order.Notes).HasMaxLength(2000);
        builder.Property(order => order.CouponCode).HasMaxLength(50);
        builder.Property(order => order.Subtotal).HasPrecision(18, 2);
        builder.Property(order => order.DiscountAmount).HasPrecision(18, 2);
        builder.Property(order => order.ShippingFee).HasPrecision(18, 2);
        builder.Property(order => order.Total).HasPrecision(18, 2);
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(order => order.PaymentMethod).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(order => order.OrderNumber).IsUnique();
        builder.HasIndex(order => new { order.UserId, order.Status });

        builder.OwnsOne(order => order.ShippingAddress, ConfigureAddress);
        builder.OwnsOne(order => order.BillingAddress, ConfigureAddress);

        builder.HasOne(order => order.User)
            .WithMany(user => user.Orders)
            .HasForeignKey(order => order.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(order => order.Items)
            .WithOne(item => item.Order)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAddress<TOwner>(OwnedNavigationBuilder<TOwner, Address> address)
        where TOwner : class
    {
        address.Property(value => value.FirstName).IsRequired().HasMaxLength(100);
        address.Property(value => value.LastName).IsRequired().HasMaxLength(100);
        address.Property(value => value.CompanyName).HasMaxLength(150);
        address.Property(value => value.Street).IsRequired().HasMaxLength(250);
        address.Property(value => value.Apartment).HasMaxLength(150);
        address.Property(value => value.City).IsRequired().HasMaxLength(100);
        address.Property(value => value.Country).IsRequired().HasMaxLength(100);
        address.Property(value => value.PostalCode).HasMaxLength(20);
        address.Property(value => value.Email).IsRequired().HasMaxLength(256);
        address.Property(value => value.Phone).IsRequired().HasMaxLength(30);
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.Property(item => item.ProductName).IsRequired().HasMaxLength(200);
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);

        builder.HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(token => token.TokenHash).IsRequired().HasMaxLength(200);
        builder.HasIndex(token => token.TokenHash).IsUnique();

        builder.HasOne(token => token.User)
            .WithMany(user => user.RefreshTokens)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(user => user.LastName).IsRequired().HasMaxLength(100);
        builder.Ignore(user => user.FullName);
    }
}
