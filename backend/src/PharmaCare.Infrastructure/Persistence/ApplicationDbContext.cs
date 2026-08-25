using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Domain.Entities;

namespace PharmaCare.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IApplicationDbContext
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    DbSet<ApplicationUser> IApplicationDbContext.Users => Users;

    public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null || !Database.IsRelational())
        {
            return NoOpTransactionScope.Instance;
        }

        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new RelationalTransactionScope(transaction);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        if (Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            ApplySqliteConverters(builder);
        }
    }

    /// <summary>
    /// SQLite (used by the automated tests) has no native <see cref="DateTimeOffset"/> or
    /// <see cref="decimal"/> storage type and cannot sort or aggregate them, so both are mapped
    /// onto types it can compare. SQL Server keeps its native mappings.
    /// </summary>
    private static void ApplySqliteConverters(ModelBuilder builder)
    {
        var dateTimeOffsetConverter = new DateTimeOffsetToBinaryConverter();
        var decimalConverter = new ValueConverter<decimal, double>(
            value => (double)value,
            value => (decimal)value);

        foreach (var property in builder.Model.GetEntityTypes()
                     .SelectMany(entityType => entityType.GetProperties()))
        {
            if (property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?))
            {
                property.SetValueConverter(dateTimeOffsetConverter);
            }
            else if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
            {
                property.SetValueConverter(decimalConverter);
            }
        }
    }
}
