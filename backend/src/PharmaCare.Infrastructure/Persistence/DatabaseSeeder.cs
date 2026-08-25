using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PharmaCare.Application.Common;
using PharmaCare.Domain.Constants;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Enums;

namespace PharmaCare.Infrastructure.Persistence;

/// <summary>
/// Creates roles, the initial administrator and the starter catalog taken from the existing shop pages.
/// </summary>
public sealed class DatabaseSeeder(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IConfiguration configuration,
    ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedAdministratorAsync();
        await SeedCatalogAsync(cancellationToken);
        await SeedCouponsAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new ApplicationRole(role));
            }
        }
    }

    private async Task SeedAdministratorAsync()
    {
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation(
                "Skipping administrator seeding because Seed:AdminEmail/Seed:AdminPassword are not configured.");
            return;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = "PharmaCare",
            LastName = "Administrator",
            CreatedAtUtc = DateTimeOffset.UtcNow,
        };

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            logger.LogError(
                "Failed to seed administrator: {Errors}",
                string.Join("; ", result.Errors.Select(error => error.Description)));
            return;
        }

        await userManager.AddToRoleAsync(admin, Roles.Admin);
        logger.LogInformation("Seeded administrator account {Email}", email);
    }

    private async Task SeedCatalogAsync(CancellationToken cancellationToken)
    {
        if (await context.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var categories = new[]
        {
            NewCategory("Cold & Flu", "Relief for colds, flu and seasonal allergies."),
            NewCategory("Vitamins & Supplements", "Daily vitamins, minerals and dietary supplements."),
            NewCategory("Skin Care", "Dermatological and everyday skin care products."),
            NewCategory("Personal Care", "Hygiene and personal care essentials."),
            NewCategory("Pain Relief", "Analgesics and anti-inflammatory medicines."),
        };

        context.Categories.AddRange(categories);

        var byName = categories.ToDictionary(category => category.Name);

        context.Products.AddRange(
            NewProduct("Umcka Cold Care", byName["Cold & Flu"], 120.00m, null, 40, "images/product_03.png", "Nature's Way", featured: true),
            NewProduct("Chanca Piedra", byName["Vitamins & Supplements"], 70.00m, null, 25, "images/product_02.png", "Herb Pharm"),
            NewProduct("CLA Core", byName["Vitamins & Supplements"], 38.00m, null, 60, "images/product_05.png", "Core Nutritionals"),
            NewProduct("Cetyl Pure", byName["Pain Relief"], 45.00m, 20.00m, 18, "images/product_04.png", "Jarrow Formulas", featured: true),
            NewProduct("Poo Pourri", byName["Personal Care"], 89.00m, 38.00m, 30, "images/product_06.png", "Poo~Pourri"),
            NewProduct("Bioderma Sensibio", byName["Skin Care"], 55.00m, null, 22, "images/product_07_large.png", "Bioderma"),
            NewProduct("Tylenol Extra Strength", byName["Pain Relief"], 15.50m, null, 120, "images/TYLENOL.png", "Tylenol", featured: true),
            NewProduct("Amoxicillin 500mg", byName["Cold & Flu"], 24.00m, null, 45, "images/product_01.png", "GSK", requiresPrescription: true));

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded starter catalog with {CategoryCount} categories", categories.Length);
    }

    private async Task SeedCouponsAsync(CancellationToken cancellationToken)
    {
        if (await context.Coupons.AnyAsync(cancellationToken))
        {
            return;
        }

        context.Coupons.AddRange(
            new Coupon
            {
                Code = "WELCOME10",
                DiscountType = DiscountType.Percentage,
                Value = 10m,
                MinimumOrderAmount = 50m,
            },
            new Coupon
            {
                Code = "SHIPFREE",
                DiscountType = DiscountType.FixedAmount,
                Value = 5m,
                MinimumOrderAmount = 30m,
            });

        await context.SaveChangesAsync(cancellationToken);
    }

    private static Category NewCategory(string name, string description) => new()
    {
        Name = name,
        Slug = Slug.From(name),
        Description = description,
    };

    private static Product NewProduct(
        string name,
        Category category,
        decimal price,
        decimal? salePrice,
        int stock,
        string imageUrl,
        string brand,
        bool featured = false,
        bool requiresPrescription = false) => new()
        {
            Name = name,
            Slug = Slug.From(name),
            Description = $"{name} available at PharmaCare.",
            Brand = brand,
            Price = price,
            SalePrice = salePrice,
            StockQuantity = stock,
            ImageUrl = imageUrl,
            Category = category,
            IsFeatured = featured,
            RequiresPrescription = requiresPrescription,
        };
}
