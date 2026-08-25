namespace PharmaCare.Domain.Entities;

/// <summary>
/// Postal address captured at checkout; persisted as an owned type on <see cref="Order"/>.
/// </summary>
public class Address
{
    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public string? CompanyName { get; set; }

    public required string Street { get; set; }

    public string? Apartment { get; set; }

    public required string City { get; set; }

    public required string Country { get; set; }

    public string? PostalCode { get; set; }

    public required string Email { get; set; }

    public required string Phone { get; set; }
}
