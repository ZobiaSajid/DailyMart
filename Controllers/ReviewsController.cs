using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize]
public class ReviewsController(
    ApplicationDbContext context) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int productId,
        int rating,
        int freshnessRating,
        string title,
        string comment)
    {
        var product = await context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction("Index", "Shop");
        }

        if (rating is < 1 or > 5 ||
            freshnessRating is < 1 or > 5)
        {
            TempData["Error"] =
                "Rating and freshness rating must be between 1 and 5.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        if (string.IsNullOrWhiteSpace(title) ||
            string.IsNullOrWhiteSpace(comment))
        {
            TempData["Error"] =
                "Review title and comment are required.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        var hasDeliveredProduct = await context.OrderItems
            .AnyAsync(item =>
                item.ProductId == productId &&
                item.Order.UserId == UserId &&
                item.Order.Status == OrderStatus.Delivered);

        if (!hasDeliveredProduct)
        {
            TempData["Error"] =
                "You can review this product after it is delivered.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        var alreadyReviewed = await context.Reviews
            .AnyAsync(review =>
                review.ProductId == productId &&
                review.UserId == UserId);

        if (alreadyReviewed)
        {
            TempData["Error"] =
                "You have already reviewed this product.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        context.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = UserId,
            Rating = rating,
            FreshnessRating = freshnessRating,
            Title = title.Trim(),
            Comment = comment.Trim(),
            IsApproved = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        TempData["Success"] =
            "Review submitted. It will appear after admin approval.";

        return RedirectToAction(
            "Details",
            "Shop",
            new { slug = product.Slug });
    }
}