using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PharmaCare.Application.Features.Admin;
using PharmaCare.Application.Features.Carts;
using PharmaCare.Application.Features.Catalog;
using PharmaCare.Application.Features.Coupons;
using PharmaCare.Application.Features.HealthTools;
using PharmaCare.Application.Features.Orders;
using PharmaCare.Application.Features.Support;

namespace PharmaCare.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StoreOptions>(configuration.GetSection(StoreOptions.SectionName));

        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), includeInternalTypes: true);

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddSingleton<IHealthToolsService, HealthToolsService>();

        return services;
    }
}
