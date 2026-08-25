using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Domain.Entities;
using CartEntity = PharmaCare.Domain.Entities.Cart;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Application.Features.Carts;

public sealed class CartService(IApplicationDbContext context, ICurrentUser currentUser) : ICartService
{
    public async Task<CartDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var cart = await LoadCartAsync(createIfMissing: false, cancellationToken);
        return cart is null ? EmptyCart() : ToDto(cart);
    }

    public async Task<CartDto> AddItemAsync(
        AddCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Quantity);

        var product = await context.Products
            .FirstOrDefaultAsync(entity => entity.Id == request.ProductId && entity.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);

        var cart = await LoadCartAsync(createIfMissing: true, cancellationToken)
            ?? throw new InvalidOperationException("Cart creation failed.");

        var existing = cart.Items.FirstOrDefault(item => item.ProductId == product.Id);
        var desiredQuantity = (existing?.Quantity ?? 0) + request.Quantity;

        EnsureStockAvailable(product, desiredQuantity);

        if (existing is null)
        {
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = product.Id,
                Product = product,
                Quantity = request.Quantity,
                UnitPrice = product.EffectivePrice,
            });
        }
        else
        {
            existing.Quantity = desiredQuantity;
            existing.UnitPrice = product.EffectivePrice;
        }

        await context.SaveChangesAsync(cancellationToken);

        return ToDto(cart);
    }

    public async Task<CartDto> UpdateItemAsync(
        Guid itemId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var cart = await RequireCartAsync(cancellationToken);
        var item = cart.Items.FirstOrDefault(entity => entity.Id == itemId)
            ?? throw new NotFoundException(nameof(CartItem), itemId);

        if (request.Quantity <= 0)
        {
            cart.Items.Remove(item);
            context.CartItems.Remove(item);
        }
        else
        {
            EnsureStockAvailable(item.Product!, request.Quantity);
            item.Quantity = request.Quantity;
        }

        await context.SaveChangesAsync(cancellationToken);

        return ToDto(cart);
    }

    public async Task<CartDto> RemoveItemAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var cart = await RequireCartAsync(cancellationToken);
        var item = cart.Items.FirstOrDefault(entity => entity.Id == itemId)
            ?? throw new NotFoundException(nameof(CartItem), itemId);

        cart.Items.Remove(item);
        context.CartItems.Remove(item);
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(cart);
    }

    public async Task<CartDto> ClearAsync(CancellationToken cancellationToken = default)
    {
        var cart = await LoadCartAsync(createIfMissing: false, cancellationToken);
        if (cart is null)
        {
            return EmptyCart();
        }

        context.CartItems.RemoveRange(cart.Items);
        cart.Items.Clear();
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(cart);
    }

    private static void EnsureStockAvailable(Product product, int quantity)
    {
        if (product.StockQuantity < quantity)
        {
            throw new BusinessRuleException(
                $"Only {product.StockQuantity} unit(s) of '{product.Name}' are in stock.");
        }
    }

    private static CartDto EmptyCart() => new(Guid.Empty, [], 0, 0m);

    private static CartDto ToDto(CartEntity cart)
    {
        var items = cart.Items
            .OrderBy(item => item.CreatedAtUtc)
            .Select(item => new CartItemDto(
                item.Id,
                item.ProductId,
                item.Product?.Name ?? string.Empty,
                item.Product?.Slug ?? string.Empty,
                item.Product?.ImageUrl,
                item.UnitPrice,
                item.Quantity,
                item.Product?.StockQuantity ?? 0,
                item.LineTotal))
            .ToList();

        return new CartDto(cart.Id, items, items.Sum(item => item.Quantity), cart.Subtotal);
    }

    private async Task<CartEntity> RequireCartAsync(CancellationToken cancellationToken) =>
        await LoadCartAsync(createIfMissing: false, cancellationToken)
        ?? throw new NotFoundException("Cart", currentUser.RequireUserId());

    private async Task<CartEntity?> LoadCartAsync(bool createIfMissing, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var cart = await context.Carts
            .Include(entity => entity.Items)
            .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(entity => entity.UserId == userId, cancellationToken);

        if (cart is not null || !createIfMissing)
        {
            return cart;
        }

        cart = new CartEntity { UserId = userId };
        context.Carts.Add(cart);

        return cart;
    }
}
