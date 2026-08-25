using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace PharmaCare.Tests.Integration;

public sealed class CatalogEndpointsTests(PharmaCareApiFactory factory) : IClassFixture<PharmaCareApiFactory>
{
    [Fact]
    public async Task GetProducts_ReturnsSeededCatalogPage()
    {
        var client = factory.CreateClient();

        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/v1/products?pageSize=5");

        page.Should().NotBeNull();
        page!.Items.Should().NotBeEmpty().And.HaveCountLessThanOrEqualTo(5);
        page.TotalCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetProducts_FiltersByPriceAndSortsAscending()
    {
        var client = factory.CreateClient();

        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>(
            "/api/v1/products?maxPrice=1000&sortBy=PriceAscending&pageSize=50");

        page!.Items.Should().BeInAscendingOrder(product => product.EffectivePrice);
        page.Items.Should().OnlyContain(product => product.EffectivePrice <= 1000);
    }

    [Fact]
    public async Task GetProductBySlug_ReturnsNotFoundForUnknownSlug()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/products/does-not-exist");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetCategories_ReturnsSeededCategories()
    {
        var client = factory.CreateClient();

        var categories = await client.GetFromJsonAsync<List<CategoryResponse>>("/api/v1/categories");

        categories.Should().NotBeNullOrEmpty();
        categories!.Should().OnlyContain(category => !string.IsNullOrWhiteSpace(category.Slug));
    }

    [Fact]
    public async Task CreateProduct_IsRejectedForAnonymousCallers()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/products", new { name = "Hack", price = 1 });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateProduct_IsRejectedForCustomers()
    {
        var client = await factory.CreateCustomerClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/products", new { name = "Hack", price = 1 });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateProduct_AsAdmin_GeneratesSlugAndReturnsCreated()
    {
        var client = await factory.CreateAdminClientAsync();
        var categories = await client.GetFromJsonAsync<List<CategoryResponse>>("/api/v1/categories");
        var name = $"Vitamin D3 {Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync("/api/v1/products", new
        {
            name,
            description = "Bone and immune support.",
            brand = "PharmaCare",
            price = 14.99m,
            stockQuantity = 40,
            categoryId = categories![0].Id,
            requiresPrescription = false,
            isFeatured = true,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var product = await response.Content.ReadFromJsonAsync<ProductResponse>();
        product!.Slug.Should().StartWith("vitamin-d3-");
        product.Price.Should().Be(14.99m);
    }

    [Fact]
    public async Task CreateProduct_RejectsInvalidPayloadWithValidationProblem()
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/products", new
        {
            name = string.Empty,
            price = -5m,
            stockQuantity = -1,
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        problem!.Errors.Should().NotBeEmpty();
    }
}
