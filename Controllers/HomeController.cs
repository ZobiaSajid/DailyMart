using System.Diagnostics;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

public class HomeController(
    ApplicationDbContext context,
    ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        var today = DateTime.UtcNow.Date;

        var model = new HomeViewModel
        {
            Categories = await context.Categories
                .AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.DisplayOrder)
                .ThenBy(category => category.Name)
                .ToListAsync(),

            DailyDeals = await context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product =>
                    product.IsActive &&
                    product.IsDailyDeal &&
                    (product.DealEndsAt == null ||
                     product.DealEndsAt >= DateTime.UtcNow) &&
                    (product.ExpiryDate == null ||
                     product.ExpiryDate.Value.Date >= today))
                .OrderByDescending(product => product.CreatedAt)
                .Take(8)
                .ToListAsync(),

            FeaturedProducts = await context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product =>
                    product.IsActive &&
                    product.IsFeatured &&
                    (product.ExpiryDate == null ||
                     product.ExpiryDate.Value.Date >= today))
                .OrderByDescending(product => product.CreatedAt)
                .Take(8)
                .ToListAsync(),

            FreshProducts = await context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product =>
                    product.IsActive &&
                    (product.Freshness == FreshnessType.Fresh ||
                     product.Freshness == FreshnessType.DairyFresh ||
                     product.Freshness == FreshnessType.BakeryFresh) &&
                    (product.ExpiryDate == null ||
                     product.ExpiryDate.Value.Date >= today))
                .OrderBy(product => product.ExpiryDate)
                .Take(8)
                .ToListAsync(),

            RecipeBundles = await context.RecipeBundles
                .AsNoTracking()
                .Include(bundle => bundle.Items)
                    .ThenInclude(item => item.Product)
                .Where(bundle => bundle.IsActive && bundle.IsFeatured)
                .OrderByDescending(bundle => bundle.CreatedAt)
                .Take(4)
                .ToListAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ??
                        HttpContext.TraceIdentifier
        });
    }
}