using PharmaCare.Domain.Common;

namespace PharmaCare.Domain.Entities;

public class ContactMessage : AuditableEntity
{
    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public required string Email { get; set; }

    public required string Subject { get; set; }

    public required string Message { get; set; }

    public bool IsHandled { get; set; }
}
