using PharmaCare.Domain.Common;

namespace PharmaCare.Domain.Entities;

public class Category : AuditableEntity, ISoftDeletable
{
    public required string Name { get; set; }

    public required string Slug { get; set; }

    public string? Description { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
