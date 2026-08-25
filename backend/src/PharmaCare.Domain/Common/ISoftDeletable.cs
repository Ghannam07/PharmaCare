namespace PharmaCare.Domain.Common;

/// <summary>
/// Marks an entity that is hidden rather than physically removed.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }

    DateTimeOffset? DeletedAtUtc { get; set; }
}
