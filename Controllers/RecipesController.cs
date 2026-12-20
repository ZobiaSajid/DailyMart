using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

public class RecipesController(
    ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var bundles = await context.RecipeBundles
            .AsNoTracking()
            .Include(bundle => bundle.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .Where(bundle => bundle.IsActive)
            .OrderByDescending(bundle => bundle.IsFeatured)
            .ThenByDescending(bundle => bundle.CreatedAt)
            .ToListAsync();

        return View(new RecipeIndexViewModel
        {
            Bundles = bundles
        });
    }

    public async Task<IActionResult> Details(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return NotFound();
        }

        var bundle = await context.RecipeBundles
            .AsNoTracking()
            .Include(item => item.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .FirstOrDefaultAsync(item =>
                item.Slug == slug &&
                item.IsActive);

        if (bundle is null)
        {
            return NotFound();
        }

        return View(new RecipeDetailsViewModel
        {
            Bundle = bundle
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBundleToCart(int bundleId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var bundle = await context.RecipeBundles
            .Include(item => item.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(item =>
                item.Id == bundleId &&
                item.IsActive);

        if (bundle is null)
        {
            TempData["Error"] = "Recipe bundle not found.";
            return RedirectToAction(nameof(Index));
        }

        var cart = await context.Carts
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.UserId == userId);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.Carts.Add(cart);
            await context.SaveChangesAsync();
        }

        var addedCount = 0;
        var skippedNames = new List<string>();

        foreach (var bundleItem in bundle.Items)
        {
            var product = bundleItem.Product;

            if (!product.IsActive ||
                product.IsExpired ||
                !product.IsInStock)
            {
                skippedNames.Add(product.Name);
                continue;
            }

            var existingCartItem = cart.Items
                .FirstOrDefault(item =>
                    item.ProductId == product.Id);

            var requestedQuantity =
                (existingCartItem?.Quantity ?? 0) +
                bundleItem.Quantity;

            var maximumAllowed = Math.Min(
                product.StockQuantity,
                product.MaximumOrderQuantity);

            if (requestedQuantity > maximumAllowed)
            {
                skippedNames.Add(product.Name);
                continue;
            }

            if (existingCartItem is null)
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = product.Id,
                    Quantity = bundleItem.Quantity,
                    UnitPrice = product.SellingPrice,
                    SubstitutionPreference =
                        SubstitutionPreference.AllowSimilarProduct,
                    CustomerNote = bundleItem.IngredientNote,
                    AddedAt = DateTime.UtcNow
                });
            }
            else
            {
                existingCartItem.Quantity = requestedQuantity;
                existingCartItem.UnitPrice = product.SellingPrice;
            }

            addedCount++;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        if (addedCount > 0)
        {
            TempData["Success"] =
                $"{bundle.Name} ingredients added to your basket.";
        }

        if (skippedNames.Any())
        {
            TempData["Error"] =
                "Some ingredients could not be added: " +
                string.Join(", ", skippedNames);
        }

        return RedirectToAction("Index", "Cart");
    }
}