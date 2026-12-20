using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize]
public class CartController(
    ApplicationDbContext context) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var cart = await GetCartAsync();

        return View(new CartViewModel
        {
            Cart = cart
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(
        int productId,
        int quantity = 1,
        SubstitutionPreference substitutionPreference =
            SubstitutionPreference.AllowSimilarProduct,
        string? customerNote = null)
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

        if (product.IsExpired)
        {
            TempData["Error"] = "This product has expired and cannot be ordered.";
            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        if (!product.IsInStock)
        {
            TempData["Error"] = "This product is out of stock.";
            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        quantity = Math.Max(quantity, product.MinimumOrderQuantity);

        var cart = await GetOrCreateCartAsync();

        var existingItem = cart.Items
            .FirstOrDefault(item => item.ProductId == productId);

        var requestedQuantity =
            (existingItem?.Quantity ?? 0) + quantity;

        var maximumAllowed = Math.Min(
            product.StockQuantity,
            product.MaximumOrderQuantity);

        if (requestedQuantity > maximumAllowed)
        {
            TempData["Error"] =
                $"Only {maximumAllowed} units of {product.Name} can be ordered.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        if (existingItem is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Quantity = quantity,
                UnitPrice = product.SellingPrice,
                SubstitutionPreference = substitutionPreference,
                CustomerNote = string.IsNullOrWhiteSpace(customerNote)
                    ? null
                    : customerNote.Trim(),
                AddedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingItem.Quantity = requestedQuantity;
            existingItem.UnitPrice = product.SellingPrice;
            existingItem.SubstitutionPreference = substitutionPreference;

            if (!string.IsNullOrWhiteSpace(customerNote))
            {
                existingItem.CustomerNote = customerNote.Trim();
            }
        }

        cart.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        TempData["Success"] = $"{product.Name} added to your basket.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int cartItemId,
        int quantity,
        SubstitutionPreference substitutionPreference,
        string? customerNote)
    {
        var item = await context.CartItems
            .Include(cartItem => cartItem.Cart)
            .Include(cartItem => cartItem.Product)
            .FirstOrDefaultAsync(cartItem =>
                cartItem.Id == cartItemId &&
                cartItem.Cart.UserId == UserId);

        if (item is null)
        {
            TempData["Error"] = "Basket item not found.";
            return RedirectToAction(nameof(Index));
        }

        if (quantity <= 0)
        {
            context.CartItems.Remove(item);
            await context.SaveChangesAsync();

            TempData["Success"] = "Item removed from your basket.";
            return RedirectToAction(nameof(Index));
        }

        var maximumAllowed = Math.Min(
            item.Product.StockQuantity,
            item.Product.MaximumOrderQuantity);

        if (item.Product.IsExpired || maximumAllowed <= 0)
        {
            TempData["Error"] =
                $"{item.Product.Name} is no longer available.";

            return RedirectToAction(nameof(Index));
        }

        if (quantity < item.Product.MinimumOrderQuantity)
        {
            TempData["Error"] =
                $"Minimum quantity for {item.Product.Name} is {item.Product.MinimumOrderQuantity}.";

            return RedirectToAction(nameof(Index));
        }

        if (quantity > maximumAllowed)
        {
            TempData["Error"] =
                $"Only {maximumAllowed} units of {item.Product.Name} can be ordered.";

            return RedirectToAction(nameof(Index));
        }

        item.Quantity = quantity;
        item.UnitPrice = item.Product.SellingPrice;
        item.SubstitutionPreference = substitutionPreference;
        item.CustomerNote = string.IsNullOrWhiteSpace(customerNote)
            ? null
            : customerNote.Trim();
        item.Cart.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        TempData["Success"] = "Basket updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var item = await context.CartItems
            .Include(cartItem => cartItem.Cart)
            .FirstOrDefaultAsync(cartItem =>
                cartItem.Id == cartItemId &&
                cartItem.Cart.UserId == UserId);

        if (item is not null)
        {
            context.CartItems.Remove(item);
            item.Cart.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();

            TempData["Success"] = "Item removed from your basket.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var cart = await GetCartAsync();

        if (cart is not null && cart.Items.Any())
        {
            context.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();

            TempData["Success"] = "Your basket has been cleared.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<Cart?> GetCartAsync()
    {
        return await context.Carts
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .FirstOrDefaultAsync(cart => cart.UserId == UserId);
    }

    private async Task<Cart> GetOrCreateCartAsync()
    {
        var cart = await context.Carts
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        if (cart is not null)
        {
            return cart;
        }

        cart = new Cart
        {
            UserId = UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        return cart;
    }
}