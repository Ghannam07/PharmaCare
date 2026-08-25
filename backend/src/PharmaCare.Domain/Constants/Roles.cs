namespace PharmaCare.Domain.Constants;

public static class Roles
{
    public const string Admin = "Admin";

    public const string Pharmacist = "Pharmacist";

    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All = [Admin, Pharmacist, Customer];
}

public static class Policies
{
    /// <summary>Back-office access: catalog, orders, coupons, dashboard.</summary>
    public const string ManageStore = nameof(ManageStore);
}
