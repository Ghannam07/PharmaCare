namespace PharmaCare.Application.Features.Carts;

public sealed record CartItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string ProductSlug,
    string? ImageUrl,
    decimal UnitPrice,
    int Quantity,
    int AvailableStock,
    decimal LineTotal);

public sealed record CartDto(Guid Id, IReadOnlyList<CartItemDto> Items, int ItemCount, decimal Subtotal);

public sealed record AddCartItemRequest(Guid ProductId, int Quantity);

public sealed record UpdateCartItemRequest(int Quantity);

public interface ICartService
{
    Task<CartDto> GetAsync(CancellationToken cancellationToken = default);

    Task<CartDto> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken = default);

    Task<CartDto> UpdateItemAsync(Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);

    Task<CartDto> RemoveItemAsync(Guid itemId, CancellationToken cancellationToken = default);

    Task<CartDto> ClearAsync(CancellationToken cancellationToken = default);
}
