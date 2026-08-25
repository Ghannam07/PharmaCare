namespace PharmaCare.Tests.Integration;

/// <summary>
/// Lightweight response shapes used by the integration tests so they assert on the
/// serialized contract rather than on internal DTO types.
/// </summary>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Slug,
    decimal Price,
    decimal? SalePrice,
    decimal EffectivePrice,
    int StockQuantity,
    bool RequiresPrescription);

public sealed record CategoryResponse(Guid Id, string Name, string Slug);

public sealed record CartResponse(Guid Id, IReadOnlyList<CartItemResponse> Items, decimal Subtotal);

public sealed record CartItemResponse(Guid Id, Guid ProductId, string ProductName, int Quantity, decimal LineTotal);

public sealed record OrderResponse(
    Guid Id,
    string OrderNumber,
    string Status,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal ShippingFee,
    decimal Total,
    IReadOnlyList<OrderItemResponse> Items);

public sealed record OrderItemResponse(Guid? ProductId, string ProductName, int Quantity, decimal LineTotal);

public sealed record BmiResponse(decimal Bmi, string Category, decimal IdealWeightKg);

public sealed record ValidationProblemResponse(string Title, int Status, Dictionary<string, string[]> Errors);
