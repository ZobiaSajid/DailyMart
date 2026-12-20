using DailyMart.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync();

        foreach (var roleName in new[] { "Admin", "Customer" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        var adminEmail = configuration["SeedAdmin:Email"];
        var adminPassword = configuration["SeedAdmin:Password"];
        var adminName = configuration["SeedAdmin:FullName"]
            ?? "DailyMart Admin";

        if (!string.IsNullOrWhiteSpace(adminEmail) &&
            !string.IsNullOrWhiteSpace(adminPassword))
        {
            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = adminName,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(
                    admin,
                    adminPassword);

                if (result.Succeeded)
                {
                    context.CustomerProfiles.Add(new CustomerProfile
                    {
                        UserId = admin.Id
                    });

                    await context.SaveChangesAsync();
                }
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }

        if (await context.Categories.AnyAsync())
        {
            return;
        }

        var categories = new List<Category>
        {
            new()
            {
                Name = "Fruits",
                Slug = "fruits",
                Description = "Fresh seasonal fruits",
                IconClass = "bi bi-apple",
                ThemeColor = "#e63946",
                DisplayOrder = 1,
                ImageUrl = "https://images.unsplash.com/photo-1560806887-1e4cd0b6cbd6?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Vegetables",
                Slug = "vegetables",
                Description = "Farm-fresh vegetables",
                IconClass = "bi bi-flower1",
                ThemeColor = "#2a9d8f",
                DisplayOrder = 2,
                ImageUrl = "https://images.unsplash.com/photo-1540420773420-3366772f4999?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Dairy & Eggs",
                Slug = "dairy-eggs",
                Description = "Milk, yogurt, cheese, and eggs",
                IconClass = "bi bi-cup-straw",
                ThemeColor = "#457b9d",
                DisplayOrder = 3,
                ImageUrl = "https://images.unsplash.com/photo-1550583724-b2692b85b150?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Bakery",
                Slug = "bakery",
                Description = "Fresh bread and baked items",
                IconClass = "bi bi-basket",
                ThemeColor = "#bc6c25",
                DisplayOrder = 4,
                ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Meat & Frozen",
                Slug = "meat-frozen",
                Description = "Chicken, meat, and frozen food",
                IconClass = "bi bi-snow",
                ThemeColor = "#6d597a",
                DisplayOrder = 5,
                ImageUrl = "https://images.unsplash.com/photo-1587593810167-a84920ea0781?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Beverages",
                Slug = "beverages",
                Description = "Juices, tea, coffee, and drinks",
                IconClass = "bi bi-cup-hot",
                ThemeColor = "#f77f00",
                DisplayOrder = 6,
                ImageUrl = "https://images.unsplash.com/photo-1600271886742-f049cd451bba?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Snacks & Pantry",
                Slug = "snacks-pantry",
                Description = "Rice, flour, snacks, and pantry essentials",
                IconClass = "bi bi-box-seam",
                ThemeColor = "#9c6644",
                DisplayOrder = 7,
                ImageUrl = "https://images.unsplash.com/photo-1586201375761-83865001e31c?auto=format&fit=crop&w=800&q=80"
            },
            new()
            {
                Name = "Household",
                Slug = "household",
                Description = "Cleaning and home essentials",
                IconClass = "bi bi-house-heart",
                ThemeColor = "#118ab2",
                DisplayOrder = 8,
                ImageUrl = "https://images.unsplash.com/photo-1610557892470-55d9e80c0bce?auto=format&fit=crop&w=800&q=80"
            }
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        var categoryBySlug = categories.ToDictionary(
            category => category.Slug);

        Product MakeProduct(
            string sku,
            string name,
            string categorySlug,
            decimal price,
            decimal? discountPrice,
            int stock,
            ProductUnit unit,
            decimal unitValue,
            FreshnessType freshness,
            string imageUrl,
            bool featured = false,
            bool dailyDeal = false,
            bool organic = false,
            bool local = true,
            int expiryDays = 30)
        {
            return new Product
            {
                Sku = sku,
                Name = name,
                Slug = name.ToLowerInvariant()
                    .Replace("&", "and")
                    .Replace(" ", "-"),
                Brand = "DailyMart Fresh",
                ShortDescription = $"Fresh {name.ToLowerInvariant()} for everyday home use.",
                Description = $"{name} is carefully selected, quality checked, and packed for safe home delivery.",
                Price = price,
                DiscountPrice = discountPrice,
                StockQuantity = stock,
                Unit = unit,
                UnitValue = unitValue,
                PackSize = $"{unitValue:0.##} {unit}",
                Freshness = freshness,
                ExpiryDate = DateTime.UtcNow.Date.AddDays(expiryDays),
                StorageInstructions = "Store in a cool and dry place. Refrigerate after opening where required.",
                NutritionInformation = "Nutrition values may vary by pack size and preparation method.",
                IsOrganic = organic,
                IsLocal = local,
                IsDailyDeal = dailyDeal,
                DealEndsAt = dailyDeal
                    ? DateTime.UtcNow.Date.AddDays(1)
                    : null,
                IsFeatured = featured,
                ImageUrl = imageUrl,
                CategoryId = categoryBySlug[categorySlug].Id
            };
        }

        var products = new List<Product>
        {
            MakeProduct("DM-FRU-001", "Fresh Bananas", "fruits", 320, 279, 80, ProductUnit.Dozen, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1571771894821-ce9b6c11b08e?auto=format&fit=crop&w=800&q=80", true, true, false, true, 5),
            MakeProduct("DM-FRU-002", "Red Apples", "fruits", 650, 579, 60, ProductUnit.Kilogram, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1560806887-1e4cd0b6cbd6?auto=format&fit=crop&w=800&q=80", true, false, true, false, 14),
            MakeProduct("DM-FRU-003", "Fresh Oranges", "fruits", 420, 369, 70, ProductUnit.Dozen, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1547514701-42782101795e?auto=format&fit=crop&w=800&q=80", false, true, false, true, 10),

            MakeProduct("DM-VEG-001", "Fresh Tomatoes", "vegetables", 240, 199, 90, ProductUnit.Kilogram, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1546094096-0df4bcaaa337?auto=format&fit=crop&w=800&q=80", true, true, false, true, 6),
            MakeProduct("DM-VEG-002", "Fresh Potatoes", "vegetables", 180, 159, 120, ProductUnit.Kilogram, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1518977676601-b53f82aba655?auto=format&fit=crop&w=800&q=80", true, false, false, true, 21),
            MakeProduct("DM-VEG-003", "Fresh Carrots", "vegetables", 220, 189, 75, ProductUnit.Kilogram, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1598170845058-32b9d6a5da37?auto=format&fit=crop&w=800&q=80", false, false, true, true, 12),

            MakeProduct("DM-DAI-001", "Fresh Milk", "dairy-eggs", 280, 259, 100, ProductUnit.Litre, 1, FreshnessType.DairyFresh, "https://images.unsplash.com/photo-1550583724-b2692b85b150?auto=format&fit=crop&w=800&q=80", true, true, false, true, 4),
            MakeProduct("DM-DAI-002", "Farm Eggs", "dairy-eggs", 420, 389, 85, ProductUnit.Dozen, 1, FreshnessType.DairyFresh, "https://images.unsplash.com/photo-1582722872445-44dc5f7e3c8f?auto=format&fit=crop&w=800&q=80", true, false, false, true, 14),
            MakeProduct("DM-DAI-003", "Greek Yogurt", "dairy-eggs", 350, 319, 55, ProductUnit.Gram, 500, FreshnessType.DairyFresh, "https://images.unsplash.com/photo-1488477181946-6428a0291777?auto=format&fit=crop&w=800&q=80", false, false, false, true, 7),

            MakeProduct("DM-BAK-001", "Whole Wheat Bread", "bakery", 220, 199, 65, ProductUnit.Pack, 1, FreshnessType.BakeryFresh, "https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=800&q=80", true, true, false, true, 3),
            MakeProduct("DM-BAK-002", "Butter Croissants", "bakery", 480, 429, 40, ProductUnit.Pack, 4, FreshnessType.BakeryFresh, "https://images.unsplash.com/photo-1555507036-ab1f4038808a?auto=format&fit=crop&w=800&q=80", false, false, false, true, 3),

            MakeProduct("DM-MEA-001", "Fresh Chicken", "meat-frozen", 850, 779, 45, ProductUnit.Kilogram, 1, FreshnessType.Fresh, "https://images.unsplash.com/photo-1587593810167-a84920ea0781?auto=format&fit=crop&w=800&q=80", true, true, false, true, 2),
            MakeProduct("DM-MEA-002", "Frozen Mixed Vegetables", "meat-frozen", 520, 469, 50, ProductUnit.Gram, 900, FreshnessType.Frozen, "https://images.unsplash.com/photo-1540420773420-3366772f4999?auto=format&fit=crop&w=800&q=80", false, false, false, true, 90),

            MakeProduct("DM-BEV-001", "Orange Juice", "beverages", 380, 339, 70, ProductUnit.Litre, 1, FreshnessType.Packaged, "https://images.unsplash.com/photo-1600271886742-f049cd451bba?auto=format&fit=crop&w=800&q=80", true, true, false, true, 30),
            MakeProduct("DM-BEV-002", "Premium Tea", "beverages", 650, 599, 60, ProductUnit.Gram, 475, FreshnessType.Packaged, "https://images.unsplash.com/photo-1544787219-7f47ccb76574?auto=format&fit=crop&w=800&q=80", false, false, false, true, 180),
            MakeProduct("DM-BEV-003", "Ground Coffee", "beverages", 1450, 1299, 35, ProductUnit.Gram, 250, FreshnessType.Packaged, "https://images.unsplash.com/photo-1559056199-641a0ac8b55e?auto=format&fit=crop&w=800&q=80", true, false, false, false, 180),

            MakeProduct("DM-PAN-001", "Basmati Rice", "snacks-pantry", 1650, 1499, 80, ProductUnit.Kilogram, 5, FreshnessType.Packaged, "https://images.unsplash.com/photo-1586201375761-83865001e31c?auto=format&fit=crop&w=800&q=80", true, true, false, true, 365),
            MakeProduct("DM-PAN-002", "Organic Honey", "snacks-pantry", 980, 899, 40, ProductUnit.Gram, 500, FreshnessType.Packaged, "https://images.unsplash.com/photo-1587049352846-4a222e784d38?auto=format&fit=crop&w=800&q=80", true, false, true, true, 365),
            MakeProduct("DM-PAN-003", "Olive Oil", "snacks-pantry", 1850, 1699, 30, ProductUnit.Millilitre, 500, FreshnessType.Packaged, "https://images.unsplash.com/photo-1474979266404-7eaacbcd87c5?auto=format&fit=crop&w=800&q=80", false, false, false, false, 365),
            MakeProduct("DM-PAN-004", "Potato Chips", "snacks-pantry", 180, 159, 110, ProductUnit.Pack, 1, FreshnessType.Packaged, "https://images.unsplash.com/photo-1566478989037-eec170784d0b?auto=format&fit=crop&w=800&q=80", false, true, false, true, 90),

            MakeProduct("DM-HOU-001", "Laundry Detergent", "household", 1250, 1149, 45, ProductUnit.Kilogram, 3, FreshnessType.Packaged, "https://images.unsplash.com/photo-1610557892470-55d9e80c0bce?auto=format&fit=crop&w=800&q=80", true, true, false, true, 730),
            MakeProduct("DM-HOU-002", "Dishwashing Liquid", "household", 420, 379, 65, ProductUnit.Millilitre, 750, FreshnessType.Packaged, "https://images.unsplash.com/photo-1583947215259-38e31be8751f?auto=format&fit=crop&w=800&q=80", false, false, false, true, 730)
        };

        context.Products.AddRange(products);
        await context.SaveChangesAsync();

        var productBySku = products.ToDictionary(product => product.Sku);

        var breakfastBundle = new RecipeBundle
        {
            Name = "Family Breakfast Bundle",
            Slug = "family-breakfast-bundle",
            Description = "Bread, eggs, milk, and orange juice for a fresh family breakfast.",
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=800&q=80",
            Servings = 4,
            PreparationMinutes = 20,
            IsFeatured = true,
            Items =
            [
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-BAK-001"].Id,
                    Quantity = 1,
                    IngredientNote = "Whole wheat bread"
                },
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-DAI-002"].Id,
                    Quantity = 1,
                    IngredientNote = "Farm eggs"
                },
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-DAI-001"].Id,
                    Quantity = 1,
                    IngredientNote = "Fresh milk"
                },
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-BEV-001"].Id,
                    Quantity = 1,
                    IngredientNote = "Orange juice"
                }
            ]
        };

        var healthyBundle = new RecipeBundle
        {
            Name = "Healthy Fresh Bundle",
            Slug = "healthy-fresh-bundle",
            Description = "Fresh fruits, vegetables, yogurt, and honey for healthy meals.",
            ImageUrl = "https://images.unsplash.com/photo-1540420773420-3366772f4999?auto=format&fit=crop&w=800&q=80",
            Servings = 4,
            PreparationMinutes = 25,
            IsFeatured = true,
            Items =
            [
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-FRU-002"].Id,
                    Quantity = 1,
                    IngredientNote = "Red apples"
                },
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-VEG-003"].Id,
                    Quantity = 1,
                    IngredientNote = "Fresh carrots"
                },
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-DAI-003"].Id,
                    Quantity = 1,
                    IngredientNote = "Greek yogurt"
                },
                new RecipeBundleItem
                {
                    ProductId = productBySku["DM-PAN-002"].Id,
                    Quantity = 1,
                    IngredientNote = "Organic honey"
                }
            ]
        };

        context.RecipeBundles.AddRange(breakfastBundle, healthyBundle);
        await context.SaveChangesAsync();
    }
}