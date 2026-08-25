using Microsoft.EntityFrameworkCore;
using PharmaCare.Domain.Entities;

namespace PharmaCare.Application.Common.Interfaces;

/// <summary>
/// Persistence abstraction consumed by application services; implemented by the EF Core context.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Category> Categories { get; }

    DbSet<Product> Products { get; }

    DbSet<Cart> Carts { get; }

    DbSet<CartItem> CartItems { get; }

    DbSet<Order> Orders { get; }

    DbSet<OrderItem> OrderItems { get; }

    DbSet<Coupon> Coupons { get; }

    DbSet<ContactMessage> ContactMessages { get; }

    DbSet<ApplicationUser> Users { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a database transaction. Providers without transaction support return a no-op scope.
    /// </summary>
    Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Unit-of-work boundary; disposing without committing rolls the work back.
/// </summary>
public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}
