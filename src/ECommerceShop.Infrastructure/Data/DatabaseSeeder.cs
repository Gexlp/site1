using ECommerceShop.Domain.Constants;
using ECommerceShop.Domain.Entities;
using ECommerceShop.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerceShop.Infrastructure.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { RoleNames.Admin, RoleNames.Customer })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@local.shop";
        var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin123!";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                DisplayName = "Administrator"
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                logger.LogWarning("Could not create admin user: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }
            else
            {
                await userManager.AddToRoleAsync(admin, RoleNames.Admin);
                logger.LogInformation("Admin user created: {Email}", adminEmail);
            }
        }

        if (await db.Categories.AnyAsync())
        {
            return;
        }

        var electronics = new Category
        {
            Id = Guid.NewGuid(),
            Name = "Электроника",
            Slug = "electronics",
            Description = "Гаджеты и аксессуары",
            SortOrder = 1,
            IsPublished = true
        };

        var home = new Category
        {
            Id = Guid.NewGuid(),
            Name = "Дом",
            Slug = "home",
            Description = "Товары для дома",
            SortOrder = 2,
            IsPublished = true
        };

        db.Categories.AddRange(electronics, home);

        var headphones = CreateProduct(electronics.Id, "Беспроводные наушники", "wireless-headphones",
            "Наушники с шумоподавлением", "WH-100", "Стандарт", 4999m, 25);
        var mug = CreateProduct(home.Id, "Керамическая кружка", "ceramic-mug",
            "Объём 350 мл", "MUG-350", "Белая", 599m, 100);

        db.Products.AddRange(headphones, mug);
        await db.SaveChangesAsync();
        logger.LogInformation("Sample catalog data seeded.");
    }

    private static Product CreateProduct(Guid categoryId, string name, string slug, string description, string sku, string variantName, decimal price, int stock)
    {
        var productId = Guid.NewGuid();
        return new Product
        {
            Id = productId,
            CategoryId = categoryId,
            Name = name,
            Slug = slug,
            Description = description,
            IsPublished = true,
            Variants =
            {
                new ProductVariant
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    Sku = sku,
                    Name = variantName,
                    Price = price,
                    StockQuantity = stock,
                    IsActive = true
                }
            }
        };
    }
}
