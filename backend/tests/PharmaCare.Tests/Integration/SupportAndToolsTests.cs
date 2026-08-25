using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace PharmaCare.Tests.Integration;

public sealed class SupportAndToolsTests(PharmaCareApiFactory factory) : IClassFixture<PharmaCareApiFactory>
{
    [Fact]
    public async Task Health_ReportsDatabaseCheck()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Healthy");
    }

    [Fact]
    public async Task Bmi_IsCalculatedServerSide()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/health-tools/bmi", new
        {
            age = 30,
            heightCm = 180,
            weightKg = 75,
            gender = "Male",
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<BmiResponse>();
        result!.Bmi.Should().Be(23.1m);
        result.Category.Should().Be("Normal weight");
        result.IdealWeightKg.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Bmi_RejectsImpossibleMeasurements()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/health-tools/bmi", new
        {
            age = 30,
            heightCm = 0,
            weightKg = -2,
            gender = "Male",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ContactMessages_AreAcceptedAnonymouslyAndVisibleToAdmins()
    {
        var anonymous = factory.CreateClient();
        var subject = $"Delivery question {Guid.NewGuid():N}";

        var submit = await anonymous.PostAsJsonAsync("/api/v1/contact", new
        {
            firstName = "Baker",
            lastName = "Ghannam",
            email = "baker@example.com",
            subject,
            message = "When do you deliver to Alexandria?",
        });

        submit.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var admin = await factory.CreateAdminClientAsync();
        var page = await admin.GetFromJsonAsync<PagedResponse<ContactMessageResponse>>("/api/v1/contact?pageSize=50");
        var message = page!.Items.Single(entry => entry.Subject == subject);
        message.IsHandled.Should().BeFalse();

        var handled = await admin.PostAsync($"/api/v1/contact/{message.Id}/handled", null);
        handled.StatusCode.Should().Be(HttpStatusCode.OK);
        (await handled.Content.ReadFromJsonAsync<ContactMessageResponse>())!.IsHandled.Should().BeTrue();
    }

    [Fact]
    public async Task ContactMessages_AreNotReadableByCustomers()
    {
        var client = await factory.CreateCustomerClientAsync();

        var response = await client.GetAsync("/api/v1/contact");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CouponPreview_ReturnsDiscountForSeededCoupon()
    {
        var client = await factory.CreateCustomerClientAsync();

        var response = await client.GetAsync("/api/v1/coupons/preview?code=WELCOME10&subtotal=200");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var preview = await response.Content.ReadFromJsonAsync<CouponPreviewResponse>();
        preview!.IsValid.Should().BeTrue();
        preview.DiscountAmount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Dashboard_IsAdminOnlyAndReturnsStats()
    {
        var customer = await factory.CreateCustomerClientAsync();
        (await customer.GetAsync("/api/v1/admin/dashboard/stats")).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);

        var admin = await factory.CreateAdminClientAsync();
        var stats = await admin.GetFromJsonAsync<DashboardResponse>("/api/v1/admin/dashboard/stats");

        stats.Should().NotBeNull();
        stats!.CustomerCount.Should().BeGreaterThan(0);
        stats.TopProducts.Should().NotBeNull();
    }

    private sealed record ContactMessageResponse(Guid Id, string Subject, bool IsHandled);

    private sealed record CouponPreviewResponse(string Code, bool IsValid, decimal DiscountAmount, string? Reason);

    private sealed record DashboardResponse(
        decimal SalesThisMonth,
        int PendingOrders,
        int CustomerCount,
        IReadOnlyList<object> TopProducts);
}
