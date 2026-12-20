using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

public class ShopController(
    ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index(
        string? search,
        string? category,
        string sort = "featured",
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool inStockOnly = false,
        bool dealsOnly = false,
        bool freshOnly = false,
        bool organicOnly = false,
        bool localOnly = false,
        int page = 1)
    {
        const int pageSize = 12;
        page = Math.Max(page, 1);

        var today = DateTime.UtcNow.Date;

        var query = context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Where(product =>
                product.IsActive &&
                product.Category.IsActive &&
                (product.ExpiryDate == null ||
                 product.ExpiryDate.Value.Date >= today));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            query = query.Where(product =>
                product.Name.ToLower().Contains(term) ||
                product.Sku.ToLower().Contains(term) ||
                (product.Brand != null &&
                 product.Brand.ToLower().Contains(term)) ||
                product.Category.Name.ToLower().Contains(term) ||
                product.ShortDescription.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(product =>
                product.Category.Slug == category);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(product =>
                (product.DiscountPrice ?? product.Price) >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(product =>
                (product.DiscountPrice ?? product.Price) <= maxPrice.Value);
        }

        if (inStockOnly)
        {
            query = query.Where(product =>
                product.StockQuantity > 0);
        }

        if (dealsOnly)
        {
            query = query.Where(product =>
                product.IsDailyDeal &&
                (product.DealEndsAt == null ||
                 product.DealEndsAt >= DateTime.UtcNow));
        }

        if (freshOnly)
        {
            query = query.Where(product =>
                product.Freshness == FreshnessType.Fresh ||
                product.Freshness == FreshnessType.DairyFresh ||
                product.Freshness == FreshnessType.BakeryFresh);
        }

        if (organicOnly)
        {
            query = query.Where(product => product.IsOrganic);
        }

        if (localOnly)
        {
            query = query.Where(product => product.IsLocal);
        }

        query = sort switch
        {
            "price-low" => query
                .OrderBy(product => product.DiscountPrice ?? product.Price)
                .ThenBy(product => product.Name),

            "price-high" => query
                .OrderByDescending(product =>
                    product.DiscountPrice ?? product.Price)
                .ThenBy(product => product.Name),

            "name" => query.OrderBy(product => product.Name),

            "newest" => query
                .OrderByDescending(product => product.CreatedAt),

            "expiry" => query
                .OrderBy(product => product.ExpiryDate == null)
                .ThenBy(product => product.ExpiryDate),

            _ => query
                .OrderByDescending(product => product.IsDailyDeal)
                .ThenByDescending(product => product.IsFeatured)
                .ThenByDescending(product => product.CreatedAt)
        };

        var totalProducts = await query.CountAsync();
        var totalPages = totalProducts == 0
            ? 1
            : (int)Math.Ceiling(totalProducts / (double)pageSize);

        page = Math.Min(page, totalPages);

        var products = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var model = new ShopViewModel
        {
            Products = products,
            Categories = await context.Categories
                .AsNoTracking()
                .Where(item => item.IsActive)
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.Name)
                .ToListAsync(),
            Search = search,
            Category = category,
            Sort = sort,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            InStockOnly = inStockOnly,
            DealsOnly = dealsOnly,
            FreshOnly = freshOnly,
            OrganicOnly = organicOnly,
            LocalOnly = localOnly,
            Page = page,
            PageSize = pageSize,
            TotalProducts = totalProducts
        };

        return View(model);
    }

    public async Task<IActionResult> Details(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return NotFound();
        }

        var product = await context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item =>
                item.Slug == slug &&
                item.IsActive &&
                item.Category.IsActive);

        if (product is null)
        {
            return NotFound();
        }

        var reviews = await context.Reviews
            .AsNoTracking()
            .Include(review => review.User)
            .Where(review =>
                review.ProductId == product.Id &&
                review.IsApproved)
            .OrderByDescending(review => review.CreatedAt)
            .ToListAsync();

        var relatedProducts = await context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .Where(item =>
                item.Id != product.Id &&
                item.CategoryId == product.CategoryId &&
                item.IsActive &&
                (item.ExpiryDate == null ||
                 item.ExpiryDate.Value.Date >= DateTime.UtcNow.Date))
            .OrderByDescending(item => item.IsFeatured)
            .ThenByDescending(item => item.CreatedAt)
            .Take(4)
            .ToListAsync();

        var canReview = false;
        var hasReviewed = false;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrWhiteSpace(userId))
        {
            hasReviewed = await context.Reviews.AnyAsync(review =>
                review.ProductId == product.Id &&
                review.UserId == userId);

            canReview = !hasReviewed &&
                await context.OrderItems.AnyAsync(item =>
                    item.ProductId == product.Id &&
                    item.Order.UserId == userId &&
                    item.Order.Status == OrderStatus.Delivered);
        }

        var model = new ProductDetailsViewModel
        {
            Product = product,
            RelatedProducts = relatedProducts,
            Reviews = reviews,
            CanReview = canReview,
            HasReviewed = hasReviewed
        };

        return View(model);
    }
}