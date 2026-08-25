using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace PharmaCare.Tests.Integration;

public sealed class ShoppingFlowTests(PharmaCareApiFactory factory) : IClassFixture<PharmaCareApiFactory>
{
    private static readonly object ShippingAddress = new
    {
        firstName = "Baker",
        lastName = "Ghannam",
        street = "12 Nile Street",
        city = "Cairo",
        country = "Egypt",
        postalCode = "11511",
        email = "baker@example.com",
        phone = "01000000000",
    };

    [Fact]
    public async Task Cart_RequiresAuthentication()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/cart");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddItem_ThenUpdateAndRemove_KeepsSubtotalConsistent()
    {
        var client = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync(minimumStock: 3);

        var afterAdd = await PostCart(client, "/api/v1/cart/items", new { productId, quantity = 2 });
        afterAdd.Items.Should().ContainSingle();
        var item = afterAdd.Items[0];
        afterAdd.Subtotal.Should().Be(item.LineTotal);

        var afterUpdate = await PutCart(client, $"/api/v1/cart/items/{item.Id}", new { quantity = 3 });
        afterUpdate.Items[0].Quantity.Should().Be(3);

        var afterRemove = await DeleteCart(client, $"/api/v1/cart/items/{item.Id}");
        afterRemove.Items.Should().BeEmpty();
        afterRemove.Subtotal.Should().Be(0);
    }

    [Fact]
    public async Task AddItem_RejectsQuantityAboveAvailableStock()
    {
        var client = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync();
        var stock = await GetStock(client, productId);

        var response = await client.PostAsJsonAsync("/api/v1/cart/items", new { productId, quantity = stock + 1 });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Checkout_CreatesOrder_DecrementsStockAndEmptiesCart()
    {
        var client = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync(minimumStock: 2);
        var stockBefore = await GetStock(client, productId);

        await PostCart(client, "/api/v1/cart/items", new { productId, quantity = 2 });

        var response = await client.PostAsJsonAsync("/api/v1/orders/checkout", new
        {
            shippingAddress = ShippingAddress,
            paymentMethod = "CashOnDelivery",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>();
        order!.OrderNumber.Should().StartWith("PC-");
        order.Status.Should().Be("Pending");
        order.Items.Should().ContainSingle().Which.Quantity.Should().Be(2);
        order.Total.Should().Be(order.Subtotal - order.DiscountAmount + order.ShippingFee);

        (await GetStock(client, productId)).Should().Be(stockBefore - 2);

        var cart = await client.GetFromJsonAsync<CartResponse>("/api/v1/cart");
        cart!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Checkout_RejectsAnEmptyCart()
    {
        var client = await factory.CreateCustomerClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/orders/checkout", new
        {
            shippingAddress = ShippingAddress,
            paymentMethod = "CashOnDelivery",
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Checkout_RejectsAnIncompleteAddress()
    {
        var client = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync();
        await PostCart(client, "/api/v1/cart/items", new { productId, quantity = 1 });

        var response = await client.PostAsJsonAsync("/api/v1/orders/checkout", new
        {
            shippingAddress = new { firstName = "Baker", email = "not-an-email" },
            paymentMethod = "CashOnDelivery",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cancelling_AnOrder_RestoresStock()
    {
        var client = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync(minimumStock: 2);
        var stockBefore = await GetStock(client, productId);
        await PostCart(client, "/api/v1/cart/items", new { productId, quantity = 1 });

        var checkout = await client.PostAsJsonAsync("/api/v1/orders/checkout", new
        {
            shippingAddress = ShippingAddress,
            paymentMethod = "CashOnDelivery",
        });
        var order = await checkout.Content.ReadFromJsonAsync<OrderResponse>();

        var cancelled = await client.PostAsync($"/api/v1/orders/{order!.Id}/cancel", null);

        cancelled.StatusCode.Should().Be(HttpStatusCode.OK);
        (await cancelled.Content.ReadFromJsonAsync<OrderResponse>())!.Status.Should().Be("Cancelled");
        (await GetStock(client, productId)).Should().Be(stockBefore);
    }

    [Fact]
    public async Task Customers_CannotReadEachOthersOrders()
    {
        var owner = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync();
        await PostCart(owner, "/api/v1/cart/items", new { productId, quantity = 1 });
        var checkout = await owner.PostAsJsonAsync("/api/v1/orders/checkout", new
        {
            shippingAddress = ShippingAddress,
            paymentMethod = "CashOnDelivery",
        });
        var order = await checkout.Content.ReadFromJsonAsync<OrderResponse>();

        var stranger = await factory.CreateCustomerClientAsync();
        var response = await stranger.GetAsync($"/api/v1/orders/{order!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_CanListAllOrdersAndAdvanceStatus()
    {
        var customer = await factory.CreateCustomerClientAsync();
        var productId = await factory.GetSeededProductIdAsync();
        await PostCart(customer, "/api/v1/cart/items", new { productId, quantity = 1 });
        var checkout = await customer.PostAsJsonAsync("/api/v1/orders/checkout", new
        {
            shippingAddress = ShippingAddress,
            paymentMethod = "CashOnDelivery",
        });
        var order = await checkout.Content.ReadFromJsonAsync<OrderResponse>();

        var admin = await factory.CreateAdminClientAsync();
        var all = await admin.GetFromJsonAsync<PagedResponse<OrderSummaryResponse>>("/api/v1/orders?pageSize=50");
        all!.Items.Should().Contain(summary => summary.Id == order!.Id);

        var updated = await admin.PutAsJsonAsync($"/api/v1/orders/{order!.Id}/status", new { status = "Paid" });
        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        (await updated.Content.ReadFromJsonAsync<OrderResponse>())!.Status.Should().Be("Paid");

        var invalid = await admin.PutAsJsonAsync($"/api/v1/orders/{order.Id}/status", new { status = "Delivered" });
        invalid.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Customers_CannotListAllOrders()
    {
        var client = await factory.CreateCustomerClientAsync();

        var response = await client.GetAsync("/api/v1/orders");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<int> GetStock(HttpClient client, Guid productId)
    {
        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/v1/products?pageSize=100");
        return page!.Items.Single(product => product.Id == productId).StockQuantity;
    }

    private static async Task<CartResponse> PostCart(HttpClient client, string url, object payload)
    {
        var response = await client.PostAsJsonAsync(url, payload);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CartResponse>())!;
    }

    private static async Task<CartResponse> PutCart(HttpClient client, string url, object payload)
    {
        var response = await client.PutAsJsonAsync(url, payload);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CartResponse>())!;
    }

    private static async Task<CartResponse> DeleteCart(HttpClient client, string url)
    {
        var response = await client.DeleteAsync(url);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CartResponse>())!;
    }

    private sealed record OrderSummaryResponse(Guid Id, string OrderNumber, string Status, decimal Total);
}
