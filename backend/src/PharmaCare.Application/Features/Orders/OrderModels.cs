using PharmaCare.Application.Common.Models;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Enums;

namespace PharmaCare.Application.Features.Orders;

public sealed record AddressDto(
    string FirstName,
    string LastName,
    string? CompanyName,
    string Street,
    string? Apartment,
    string City,
    string Country,
    string? PostalCode,
    string Email,
    string Phone);

public sealed record OrderItemDto(
    Guid? ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    AddressDto ShippingAddress,
    AddressDto? BillingAddress,
    string? Notes,
    string? CouponCode,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal ShippingFee,
    decimal Total,
    DateTimeOffset PlacedAtUtc,
    IReadOnlyList<OrderItemDto> Items);

public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal Total,
    int ItemCount,
    string CustomerName,
    DateTimeOffset PlacedAtUtc);

public sealed record CheckoutRequest(
    AddressDto ShippingAddress,
    AddressDto? BillingAddress,
    PaymentMethod PaymentMethod,
    string? CouponCode,
    string? Notes);

public sealed record UpdateOrderStatusRequest(OrderStatus Status);

public sealed record OrderQuery : PaginationQuery
{
    public OrderStatus? Status { get; init; }

    public string? Search { get; init; }
}

public static class OrderMappings
{
    public static AddressDto ToDto(this Address address) => new(
        address.FirstName,
        address.LastName,
        address.CompanyName,
        address.Street,
        address.Apartment,
        address.City,
        address.Country,
        address.PostalCode,
        address.Email,
        address.Phone);

    public static Address ToEntity(this AddressDto dto) => new()
    {
        FirstName = dto.FirstName.Trim(),
        LastName = dto.LastName.Trim(),
        CompanyName = dto.CompanyName,
        Street = dto.Street.Trim(),
        Apartment = dto.Apartment,
        City = dto.City.Trim(),
        Country = dto.Country.Trim(),
        PostalCode = dto.PostalCode,
        Email = dto.Email.Trim(),
        Phone = dto.Phone.Trim(),
    };

    public static OrderDto ToDto(this Order order) => new(
        order.Id,
        order.OrderNumber,
        order.Status,
        order.PaymentMethod,
        order.ShippingAddress.ToDto(),
        order.BillingAddress?.ToDto(),
        order.Notes,
        order.CouponCode,
        order.Subtotal,
        order.DiscountAmount,
        order.ShippingFee,
        order.Total,
        order.CreatedAtUtc,
        order.Items
            .Select(item => new OrderItemDto(
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal))
            .ToList());
}
