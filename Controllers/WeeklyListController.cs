using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize]
public class WeeklyListController(
    ApplicationDbContext context) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var weeklyList = await GetWeeklyListAsync();

        var suggestedProducts = await context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Where(product =>
                product.IsActive &&
                product.IsFeatured &&
                (product.ExpiryDate == null ||
                 product.ExpiryDate.Value.Date >= DateTime.UtcNow.Date))
            .OrderByDescending(product => product.CreatedAt)
            .Take(8)
            .ToListAsync();

        return View(new WeeklyListViewModel
        {
            WeeklyList = weeklyList,
            SuggestedProducts = suggestedProducts
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettings(
        string name,
        DayOfWeek preferredShoppingDay)
    {
        var weeklyList = await GetOrCreateWeeklyListAsync();

        weeklyList.Name = string.IsNullOrWhiteSpace(name)
            ? "My Weekly Groceries"
            : name.Trim();

        weeklyList.PreferredShoppingDay = preferredShoppingDay;
        weeklyList.IsActive = true;

        await context.SaveChangesAsync();

        TempData["Success"] = "Weekly grocery list settings saved.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddProduct(
        int productId,
        int quantity = 1,
        string? note = null)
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

        quantity = Math.Clamp(
            quantity,
            product.MinimumOrderQuantity,
            product.MaximumOrderQuantity);

        var weeklyList = await GetOrCreateWeeklyListAsync();

        var existingItem = weeklyList.Items
            .FirstOrDefault(item => item.ProductId == productId);

        if (existingItem is null)
        {
            weeklyList.Items.Add(new WeeklyGroceryListItem
            {
                ProductId = productId,
                Quantity = quantity,
                Note = string.IsNullOrWhiteSpace(note)
                    ? null
                    : note.Trim()
            });
        }
        else
        {
            existingItem.Quantity = Math.Min(
                existingItem.Quantity + quantity,
                product.MaximumOrderQuantity);

            if (!string.IsNullOrWhiteSpace(note))
            {
                existingItem.Note = note.Trim();
            }
        }

        await context.SaveChangesAsync();

        TempData["Success"] =
            $"{product.Name} added to your weekly grocery list.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateItem(
        int weeklyListItemId,
        int quantity,
        string? note)
    {
        var item = await context.WeeklyGroceryListItems
            .Include(listItem => listItem.WeeklyGroceryList)
            .Include(listItem => listItem.Product)
            .FirstOrDefaultAsync(listItem =>
                listItem.Id == weeklyListItemId &&
                listItem.WeeklyGroceryList.UserId == UserId);

        if (item is null)
        {
            TempData["Error"] = "Weekly list item not found.";
            return RedirectToAction(nameof(Index));
        }

        if (quantity <= 0)
        {
            context.WeeklyGroceryListItems.Remove(item);
            await context.SaveChangesAsync();

            TempData["Success"] = "Item removed from weekly list.";
            return RedirectToAction(nameof(Index));
        }

        item.Quantity = Math.Clamp(
            quantity,
            item.Product.MinimumOrderQuantity,
            item.Product.MaximumOrderQuantity);

        item.Note = string.IsNullOrWhiteSpace(note)
            ? null
            : note.Trim();

        await context.SaveChangesAsync();

        TempData["Success"] = "Weekly list item updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveItem(int weeklyListItemId)
    {
        var item = await context.WeeklyGroceryListItems
            .Include(listItem => listItem.WeeklyGroceryList)
            .FirstOrDefaultAsync(listItem =>
                listItem.Id == weeklyListItemId &&
                listItem.WeeklyGroceryList.UserId == UserId);

        if (item is not null)
        {
            context.WeeklyGroceryListItems.Remove(item);
            await context.SaveChangesAsync();

            TempData["Success"] = "Item removed from weekly list.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAllToCart()
    {
        var weeklyList = await GetWeeklyListAsync();

        if (weeklyList is null || !weeklyList.Items.Any())
        {
            TempData["Error"] = "Your weekly grocery list is empty.";
            return RedirectToAction(nameof(Index));
        }

        var cart = await context.Carts
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.UserId == UserId);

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

        var addedCount = 0;
        var skippedNames = new List<string>();

        foreach (var listItem in weeklyList.Items)
        {
            var product = listItem.Product;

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
                listItem.Quantity;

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
                    Quantity = listItem.Quantity,
                    UnitPrice = product.SellingPrice,
                    SubstitutionPreference =
                        SubstitutionPreference.AllowSimilarProduct,
                    CustomerNote = listItem.Note,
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
                $"{addedCount} weekly grocery items added to your basket.";
        }

        if (skippedNames.Any())
        {
            TempData["Error"] =
                "Some items could not be added: " +
                string.Join(", ", skippedNames);
        }

        return RedirectToAction("Index", "Cart");
    }

    private async Task<WeeklyGroceryList?> GetWeeklyListAsync()
    {
        return await context.WeeklyGroceryLists
            .Include(list => list.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .FirstOrDefaultAsync(list =>
                list.UserId == UserId &&
                list.IsActive);
    }

    private async Task<WeeklyGroceryList> GetOrCreateWeeklyListAsync()
    {
        var weeklyList = await context.WeeklyGroceryLists
            .Include(list => list.Items)
            .FirstOrDefaultAsync(list =>
                list.UserId == UserId &&
                list.IsActive);

        if (weeklyList is not null)
        {
            return weeklyList;
        }

        weeklyList = new WeeklyGroceryList
        {
            UserId = UserId,
            Name = "My Weekly Groceries",
            PreferredShoppingDay = DayOfWeek.Saturday,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        context.WeeklyGroceryLists.Add(weeklyList);
        await context.SaveChangesAsync();

        return weeklyList;
    }
}