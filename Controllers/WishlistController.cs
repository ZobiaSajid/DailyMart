using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize]
public class WishlistController(
    ApplicationDbContext context) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var items = await context.WishlistItems
            .AsNoTracking()
            .Include(item => item.Product)
                .ThenInclude(product => product.Category)
            .Where(item => item.UserId == UserId)
            .OrderBy(item => item.Priority)
            .ThenByDescending(item => item.AddedAt)
            .ToListAsync();

        return View(new WishlistViewModel
        {
            Items = items
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId)
    {
        var product = await context.Products
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction("Index", "Shop");
        }

        var alreadyExists = await context.WishlistItems
            .AnyAsync(item =>
                item.UserId == UserId &&
                item.ProductId == productId);

        if (alreadyExists)
        {
            TempData["Error"] = "This product is already in your wishlist.";
            return RedirectToAction(nameof(Index));
        }

        context.WishlistItems.Add(new WishlistItem
        {
            UserId = UserId,
            ProductId = productId,
            Priority = 1,
            NotifyWhenOnSale = true,
            AddedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        TempData["Success"] = $"{product.Name} added to your wishlist.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int wishlistItemId,
        int priority,
        bool notifyWhenOnSale)
    {
        var item = await context.WishlistItems
            .FirstOrDefaultAsync(wishlistItem =>
                wishlistItem.Id == wishlistItemId &&
                wishlistItem.UserId == UserId);

        if (item is null)
        {
            TempData["Error"] = "Wishlist item not found.";
            return RedirectToAction(nameof(Index));
        }

        item.Priority = Math.Clamp(priority, 1, 5);
        item.NotifyWhenOnSale = notifyWhenOnSale;

        await context.SaveChangesAsync();

        TempData["Success"] = "Wishlist item updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int wishlistItemId)
    {
        var item = await context.WishlistItems
            .FirstOrDefaultAsync(wishlistItem =>
                wishlistItem.Id == wishlistItemId &&
                wishlistItem.UserId == UserId);

        if (item is not null)
        {
            context.WishlistItems.Remove(item);
            await context.SaveChangesAsync();

            TempData["Success"] = "Item removed from your wishlist.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveToCart(int wishlistItemId)
    {
        var item = await context.WishlistItems
            .Include(wishlistItem => wishlistItem.Product)
            .FirstOrDefaultAsync(wishlistItem =>
                wishlistItem.Id == wishlistItemId &&
                wishlistItem.UserId == UserId);

        if (item is null)
        {
            TempData["Error"] = "Wishlist item not found.";
            return RedirectToAction(nameof(Index));
        }

        if (!item.Product.IsInStock || item.Product.IsExpired)
        {
            TempData["Error"] =
                $"{item.Product.Name} is not available for ordering.";

            return RedirectToAction(nameof(Index));
        }

        var cart = await context.Carts
            .Include(cartItem => cartItem.Items)
            .FirstOrDefaultAsync(cartItem => cartItem.UserId == UserId);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId = UserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.Carts.Add(cart);
            await context.SaveChangesAsync();
        }

        var existingCartItem = cart.Items
            .FirstOrDefault(cartItem =>
                cartItem.ProductId == item.ProductId);

        var requestedQuantity =
            (existingCartItem?.Quantity ?? 0) +
            item.Product.MinimumOrderQuantity;

        var maximumAllowed = Math.Min(
            item.Product.StockQuantity,
            item.Product.MaximumOrderQuantity);

        if (requestedQuantity > maximumAllowed)
        {
            TempData["Error"] =
                $"Only {maximumAllowed} units of {item.Product.Name} can be ordered.";

            return RedirectToAction(nameof(Index));
        }

        if (existingCartItem is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = item.ProductId,
                Quantity = item.Product.MinimumOrderQuantity,
                UnitPrice = item.Product.SellingPrice,
                SubstitutionPreference =
                    SubstitutionPreference.AllowSimilarProduct,
                AddedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingCartItem.Quantity = requestedQuantity;
            existingCartItem.UnitPrice = item.Product.SellingPrice;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        context.WishlistItems.Remove(item);

        await context.SaveChangesAsync();

        TempData["Success"] =
            $"{item.Product.Name} moved to your basket.";

        return RedirectToAction("Index", "Cart");
    }
}