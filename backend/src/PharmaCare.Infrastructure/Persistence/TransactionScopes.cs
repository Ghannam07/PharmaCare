using Microsoft.EntityFrameworkCore.Storage;
using PharmaCare.Application.Common.Interfaces;

namespace PharmaCare.Infrastructure.Persistence;

internal sealed class RelationalTransactionScope(IDbContextTransaction transaction) : ITransactionScope
{
    public Task CommitAsync(CancellationToken cancellationToken = default) =>
        transaction.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}

/// <summary>
/// Used by providers without transaction support (e.g. the in-memory provider in tests).
/// </summary>
internal sealed class NoOpTransactionScope : ITransactionScope
{
    public static readonly NoOpTransactionScope Instance = new();

    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
