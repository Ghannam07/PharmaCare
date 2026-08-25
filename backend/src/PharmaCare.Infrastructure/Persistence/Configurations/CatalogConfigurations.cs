using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaCare.Domain.Entities;

namespace PharmaCare.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.Property(category => category.Name).IsRequired().HasMaxLength(120);
        builder.Property(category => category.Slug).IsRequired().HasMaxLength(140);
        builder.Property(category => category.Description).HasMaxLength(1000);

        builder.HasIndex(category => category.Slug).IsUnique();
        builder.HasQueryFilter(category => !category.IsDeleted);
    }
}

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(product => product.Name).IsRequired().HasMaxLength(200);
        builder.Property(product => product.Slug).IsRequired().HasMaxLength(220);
        builder.Property(product => product.Description).HasMaxLength(4000);
        builder.Property(product => product.Brand).HasMaxLength(120);
        builder.Property(product => product.ImageUrl).HasMaxLength(500);
        builder.Property(product => product.Price).HasPrecision(18, 2);
        builder.Property(product => product.SalePrice).HasPrecision(18, 2);

        builder.HasIndex(product => product.Slug).IsUnique();
        builder.HasIndex(product => new { product.CategoryId, product.IsActive });
        builder.HasIndex(product => product.Brand);

        builder.HasOne(product => product.Category)
            .WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(product => !product.IsDeleted);
    }
}

public sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.Property(coupon => coupon.Code).IsRequired().HasMaxLength(50);
        builder.Property(coupon => coupon.Value).HasPrecision(18, 2);
        builder.Property(coupon => coupon.MinimumOrderAmount).HasPrecision(18, 2);

        builder.HasIndex(coupon => coupon.Code).IsUnique();
    }
}

public sealed class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.Property(message => message.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(message => message.LastName).IsRequired().HasMaxLength(100);
        builder.Property(message => message.Email).IsRequired().HasMaxLength(256);
        builder.Property(message => message.Subject).IsRequired().HasMaxLength(200);
        builder.Property(message => message.Message).IsRequired().HasMaxLength(4000);

        builder.HasIndex(message => message.IsHandled);
    }
}
