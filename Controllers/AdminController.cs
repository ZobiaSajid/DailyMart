using System.Globalization;
using System.Text;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.Services;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    NotificationService notificationService,
    IWebHostEnvironment environment) : Controller
{
    public async Task<IActionResult> Index()
    {
        var today = DateTime.UtcNow.Date;
        var nearExpiryLimit = today.AddDays(7);

        var deliveredOrders = context.Orders
            .Where(order => order.Status == OrderStatus.Delivered);

        var model = new AdminDashboardViewModel
        {
            TotalCustomers = await userManager.Users.CountAsync(),
            TotalProducts = await context.Products.CountAsync(),
            TotalCategories = await context.Categories.CountAsync(),
            TotalOrders = await context.Orders.CountAsync(),
            PendingOrders = await context.Orders.CountAsync(order =>
                order.Status == OrderStatus.Pending),
            PackingOrders = await context.Orders.CountAsync(order =>
                order.Status == OrderStatus.Packing),
            OutForDeliveryOrders = await context.Orders.CountAsync(order =>
                order.Status == OrderStatus.OutForDelivery),
            DeliveredOrders = await deliveredOrders.CountAsync(),
            TotalSales = await deliveredOrders
                .SumAsync(order => (decimal?)order.TotalAmount) ?? 0,
            TodaySales = await deliveredOrders
                .Where(order => order.DeliveredAt >= today)
                .SumAsync(order => (decimal?)order.TotalAmount) ?? 0,
            RecentOrders = await context.Orders
                .AsNoTracking()
                .Include(order => order.User)
                .Include(order => order.Items)
                .OrderByDescending(order => order.PlacedAt)
                .Take(8)
                .ToListAsync(),
            LowStockProducts = await context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product =>
                    product.IsActive &&
                    product.StockQuantity <= 10)
                .OrderBy(product => product.StockQuantity)
                .Take(8)
                .ToListAsync(),
            NearExpiryProducts = await context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product =>
                    product.IsActive &&
                    product.ExpiryDate != null &&
                    product.ExpiryDate.Value.Date >= today &&
                    product.ExpiryDate.Value.Date <= nearExpiryLimit)
                .OrderBy(product => product.ExpiryDate)
                .Take(8)
                .ToListAsync(),
            TopProducts = await GetTopProductsAsync(5),
            OrderStatusReport = await GetOrderStatusReportAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Products(
        string? search,
        string? category)
    {
        var query = context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            query = query.Where(product =>
                product.Name.ToLower().Contains(term) ||
                product.Sku.ToLower().Contains(term) ||
                (product.Brand != null &&
                 product.Brand.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(product =>
                product.Category.Slug == category);
        }

        var model = new AdminProductListViewModel
        {
            Products = await query
                .OrderByDescending(product => product.CreatedAt)
                .ToListAsync(),
            Search = search,
            Category = category,
            Categories = await context.Categories
                .AsNoTracking()
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.Name)
                .ToListAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> CreateProduct()
    {
        var model = new ProductFormViewModel
        {
            Categories = await GetCategoryOptionsAsync()
        };

        return View("ProductForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(
        ProductFormViewModel model)
    {
        await ValidateProductFormAsync(model, null);

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoryOptionsAsync();
            return View("ProductForm", model);
        }

        var imageUrl = await SaveImageAsync(
            model.ImageFile,
            "products",
            model.ImageUrl);

        var product = new Product
        {
            Sku = model.Sku.Trim().ToUpperInvariant(),
            Name = model.Name.Trim(),
            Slug = await CreateUniqueProductSlugAsync(model.Name, null),
            Brand = model.Brand?.Trim(),
            ShortDescription = model.ShortDescription.Trim(),
            Description = model.Description.Trim(),
            Price = model.Price,
            DiscountPrice = model.DiscountPrice,
            StockQuantity = model.StockQuantity,
            ImageUrl = imageUrl,
            Unit = model.Unit,
            UnitValue = model.UnitValue,
            PackSize = model.PackSize?.Trim(),
            Freshness = model.Freshness,
            ExpiryDate = model.ExpiryDate,
            StorageInstructions = model.StorageInstructions?.Trim(),
            NutritionInformation = model.NutritionInformation?.Trim(),
            IsOrganic = model.IsOrganic,
            IsLocal = model.IsLocal,
            IsDailyDeal = model.IsDailyDeal,
            DealEndsAt = model.DealEndsAt,
            MinimumOrderQuantity = model.MinimumOrderQuantity,
            MaximumOrderQuantity = model.MaximumOrderQuantity,
            IsActive = model.IsActive,
            IsFeatured = model.IsFeatured,
            CategoryId = model.CategoryId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        TempData["Success"] = "Product created successfully.";

        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Sku = product.Sku,
            Name = product.Name,
            Brand = product.Brand,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            Price = product.Price,
            DiscountPrice = product.DiscountPrice,
            StockQuantity = product.StockQuantity,
            ImageUrl = product.ImageUrl,
            Unit = product.Unit,
            UnitValue = product.UnitValue,
            PackSize = product.PackSize,
            Freshness = product.Freshness,
            ExpiryDate = product.ExpiryDate,
            StorageInstructions = product.StorageInstructions,
            NutritionInformation = product.NutritionInformation,
            IsOrganic = product.IsOrganic,
            IsLocal = product.IsLocal,
            IsDailyDeal = product.IsDailyDeal,
            DealEndsAt = product.DealEndsAt,
            MinimumOrderQuantity = product.MinimumOrderQuantity,
            MaximumOrderQuantity = product.MaximumOrderQuantity,
            IsActive = product.IsActive,
            IsFeatured = product.IsFeatured,
            CategoryId = product.CategoryId,
            Categories = await GetCategoryOptionsAsync()
        };

        return View("ProductForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(
        ProductFormViewModel model)
    {
        var product = await context.Products
            .FirstOrDefaultAsync(item => item.Id == model.Id);

        if (product is null)
        {
            return NotFound();
        }

        await ValidateProductFormAsync(model, model.Id);

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoryOptionsAsync();
            return View("ProductForm", model);
        }

        var imageUrl = await SaveImageAsync(
            model.ImageFile,
            "products",
            model.ImageUrl ?? product.ImageUrl);

        product.Sku = model.Sku.Trim().ToUpperInvariant();
        product.Name = model.Name.Trim();
        product.Slug = await CreateUniqueProductSlugAsync(
            model.Name,
            model.Id);
        product.Brand = model.Brand?.Trim();
        product.ShortDescription = model.ShortDescription.Trim();
        product.Description = model.Description.Trim();
        product.Price = model.Price;
        product.DiscountPrice = model.DiscountPrice;
        product.StockQuantity = model.StockQuantity;
        product.ImageUrl = imageUrl;
        product.Unit = model.Unit;
        product.UnitValue = model.UnitValue;
        product.PackSize = model.PackSize?.Trim();
        product.Freshness = model.Freshness;
        product.ExpiryDate = model.ExpiryDate;
        product.StorageInstructions =
            model.StorageInstructions?.Trim();
        product.NutritionInformation =
            model.NutritionInformation?.Trim();
        product.IsOrganic = model.IsOrganic;
        product.IsLocal = model.IsLocal;
        product.IsDailyDeal = model.IsDailyDeal;
        product.DealEndsAt = model.DealEndsAt;
        product.MinimumOrderQuantity =
            model.MinimumOrderQuantity;
        product.MaximumOrderQuantity =
            model.MaximumOrderQuantity;
        product.IsActive = model.IsActive;
        product.IsFeatured = model.IsFeatured;
        product.CategoryId = model.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        TempData["Success"] = "Product updated successfully.";

        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await context.Products
            .FirstOrDefaultAsync(item => item.Id == id);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction(nameof(Products));
        }

        var hasOrders = await context.OrderItems
            .AnyAsync(item => item.ProductId == id);

        if (hasOrders)
        {
            product.IsActive = false;
            product.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();

            TempData["Success"] =
                "Product has order history, so it was deactivated instead of deleted.";
        }
        else
        {
            context.Products.Remove(product);
            await context.SaveChangesAsync();

            TempData["Success"] = "Product deleted successfully.";
        }

        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Categories()
    {
        var categories = await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name)
            .ToListAsync();

        var productCounts = await context.Products
            .GroupBy(product => product.CategoryId)
            .Select(group => new
            {
                CategoryId = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.CategoryId,
                item => item.Count);

        return View(new AdminCategoryListViewModel
        {
            Categories = categories,
            ProductCounts = productCounts
        });
    }

    public IActionResult CreateCategory()
    {
        return View("CategoryForm", new CategoryFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(
        CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("CategoryForm", model);
        }

        var imageUrl = await SaveImageAsync(
            model.ImageFile,
            "categories",
            model.ImageUrl);

        var category = new Category
        {
            Name = model.Name.Trim(),
            Slug = await CreateUniqueCategorySlugAsync(
                model.Name,
                null),
            Description = model.Description?.Trim(),
            ImageUrl = imageUrl,
            IconClass = model.IconClass?.Trim(),
            ThemeColor = model.ThemeColor?.Trim(),
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        TempData["Success"] = "Category created successfully.";

        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        return View("CategoryForm", new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            ImageUrl = category.ImageUrl,
            IconClass = category.IconClass,
            ThemeColor = category.ThemeColor,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(
        CategoryFormViewModel model)
    {
        var category = await context.Categories
            .FirstOrDefaultAsync(item => item.Id == model.Id);

        if (category is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("CategoryForm", model);
        }

        var imageUrl = await SaveImageAsync(
            model.ImageFile,
            "categories",
            model.ImageUrl ?? category.ImageUrl);

        category.Name = model.Name.Trim();
        category.Slug = await CreateUniqueCategorySlugAsync(
            model.Name,
            model.Id);
        category.Description = model.Description?.Trim();
        category.ImageUrl = imageUrl;
        category.IconClass = model.IconClass?.Trim();
        category.ThemeColor = model.ThemeColor?.Trim();
        category.DisplayOrder = model.DisplayOrder;
        category.IsActive = model.IsActive;

        await context.SaveChangesAsync();

        TempData["Success"] = "Category updated successfully.";

        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await context.Categories
            .FirstOrDefaultAsync(item => item.Id == id);

        if (category is null)
        {
            TempData["Error"] = "Category not found.";
            return RedirectToAction(nameof(Categories));
        }

        var hasProducts = await context.Products
            .AnyAsync(product => product.CategoryId == id);

        if (hasProducts)
        {
            TempData["Error"] =
                "Category cannot be deleted because it contains products.";

            return RedirectToAction(nameof(Categories));
        }

        context.Categories.Remove(category);
        await context.SaveChangesAsync();

        TempData["Success"] = "Category deleted successfully.";

        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> Orders(
        string? search,
        string? status)
    {
        var query = context.Orders
            .AsNoTracking()
            .Include(order => order.User)
            .Include(order => order.Items)
            .Include(order => order.Payment)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            query = query.Where(order =>
                order.OrderNumber.ToLower().Contains(term) ||
                order.CustomerName.ToLower().Contains(term) ||
                order.CustomerPhone.Contains(term) ||
                order.User.Email!.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<OrderStatus>(
                status,
                true,
                out var parsedStatus))
        {
            query = query.Where(order =>
                order.Status == parsedStatus);
        }

        return View(new AdminOrderListViewModel
        {
            Orders = await query
                .OrderByDescending(order => order.PlacedAt)
                .ToListAsync(),
            Search = search,
            Status = status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(
        int id,
        OrderStatus status)
    {
        var order = await context.Orders
            .Include(item => item.Items)
            .Include(item => item.Payment)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (order is null)
        {
            TempData["Error"] = "Order not found.";
            return RedirectToAction(nameof(Orders));
        }

        if (order.Status == OrderStatus.Cancelled &&
            status != OrderStatus.Cancelled)
        {
            TempData["Error"] =
                "Cancelled orders cannot be reopened.";

            return RedirectToAction(nameof(Orders));
        }

        if (order.Status == OrderStatus.Delivered &&
            status != OrderStatus.Delivered)
        {
            TempData["Error"] =
                "Delivered orders cannot be changed.";

            return RedirectToAction(nameof(Orders));
        }

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        try
        {
            if (status == OrderStatus.Cancelled &&
                order.Status != OrderStatus.Cancelled)
            {
                foreach (var item in order.Items)
                {
                    var product = await context.Products
                        .FirstOrDefaultAsync(product =>
                            product.Id == item.ProductId);

                    if (product is not null)
                    {
                        product.StockQuantity += item.Quantity;
                        product.UpdatedAt = DateTime.UtcNow;
                    }
                }

                order.CancelledAt = DateTime.UtcNow;

                if (order.Payment is not null)
                {
                    order.Payment.Status =
                        order.Payment.Status == PaymentStatus.Paid
                            ? PaymentStatus.Refunded
                            : PaymentStatus.Failed;
                    order.Payment.UpdatedAt = DateTime.UtcNow;
                }
            }

            if (status == OrderStatus.Packed)
            {
                order.PackedAt = DateTime.UtcNow;
            }

            if (status == OrderStatus.Delivered)
            {
                order.DeliveredAt = DateTime.UtcNow;

                if (order.Payment is not null)
                {
                    order.Payment.Status = PaymentStatus.Paid;
                    order.Payment.PaidAt = DateTime.UtcNow;
                    order.Payment.UpdatedAt = DateTime.UtcNow;
                }
            }

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        await notificationService.NotifyUserAsync(
            order.UserId,
            status == OrderStatus.Cancelled
                ? NotificationType.OrderCancelled
                : NotificationType.OrderStatusChanged,
            "Order Status Updated",
            $"Your DailyMart order {order.OrderNumber} is now {status}.",
            $"/Orders/Details/{order.Id}");

        TempData["Success"] =
            $"Order {order.OrderNumber} updated to {status}.";

        return RedirectToAction(nameof(Orders));
    }

    public async Task<IActionResult> Customers(string? search)
    {
        var users = await userManager.Users
            .AsNoTracking()
            .OrderByDescending(user => user.CreatedAt)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            users = users
                .Where(user =>
                    user.FullName.ToLower().Contains(term) ||
                    (user.Email != null &&
                     user.Email.ToLower().Contains(term)) ||
                    (user.PhoneNumber != null &&
                     user.PhoneNumber.Contains(term)))
                .ToList();
        }

        var customers = new List<AdminCustomerViewModel>();

        foreach (var user in users)
        {
            var orders = await context.Orders
                .AsNoTracking()
                .Where(order => order.UserId == user.Id)
                .ToListAsync();

            customers.Add(new AdminCustomerViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                CreatedAt = user.CreatedAt,
                OrderCount = orders.Count,
                TotalSpent = orders
                    .Where(order =>
                        order.Status == OrderStatus.Delivered)
                    .Sum(order => order.TotalAmount),
                LastOrderAt = orders
                    .OrderByDescending(order => order.PlacedAt)
                    .Select(order => (DateTime?)order.PlacedAt)
                    .FirstOrDefault(),
                IsLockedOut =
                    user.LockoutEnd.HasValue &&
                    user.LockoutEnd.Value > DateTimeOffset.UtcNow,
                IsAdmin = await userManager.IsInRoleAsync(
                    user,
                    "Admin")
            });
        }

        return View(new AdminCustomerListViewModel
        {
            Customers = customers,
            Search = search
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCustomerLock(string id)
    {
        var user = await userManager.FindByIdAsync(id);

        if (user is null)
        {
            TempData["Error"] = "Customer not found.";
            return RedirectToAction(nameof(Customers));
        }

        if (await userManager.IsInRoleAsync(user, "Admin"))
        {
            TempData["Error"] =
                "Admin accounts cannot be locked from this page.";

            return RedirectToAction(nameof(Customers));
        }

        var isLocked =
            user.LockoutEnd.HasValue &&
            user.LockoutEnd.Value > DateTimeOffset.UtcNow;

        await userManager.SetLockoutEndDateAsync(
            user,
            isLocked
                ? null
                : DateTimeOffset.UtcNow.AddYears(100));

        TempData["Success"] = isLocked
            ? "Customer account unlocked."
            : "Customer account locked.";

        return RedirectToAction(nameof(Customers));
    }

    public async Task<IActionResult> Reviews(string? status)
    {
        var query = context.Reviews
            .AsNoTracking()
            .Include(review => review.Product)
            .Include(review => review.User)
            .AsQueryable();

        if (status == "approved")
        {
            query = query.Where(review => review.IsApproved);
        }
        else if (status == "pending")
        {
            query = query.Where(review => !review.IsApproved);
        }

        return View(new AdminReviewListViewModel
        {
            Reviews = await query
                .OrderByDescending(review => review.CreatedAt)
                .ToListAsync(),
            Status = status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveReview(int id)
    {
        var review = await context.Reviews
            .Include(item => item.Product)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (review is null)
        {
            TempData["Error"] = "Review not found.";
            return RedirectToAction(nameof(Reviews));
        }

        review.IsApproved = true;
        review.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        await notificationService.NotifyUserAsync(
            review.UserId,
            NotificationType.ReviewApproved,
            "Review Approved",
            $"Your review for {review.Product.Name} is now visible.",
            $"/Shop/Details/{review.Product.Slug}");

        TempData["Success"] = "Review approved successfully.";

        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await context.Reviews
            .FirstOrDefaultAsync(item => item.Id == id);

        if (review is not null)
        {
            context.Reviews.Remove(review);
            await context.SaveChangesAsync();

            TempData["Success"] = "Review deleted successfully.";
        }

        return RedirectToAction(nameof(Reviews));
    }

    public async Task<IActionResult> Reports()
    {
        var deliveredOrders = context.Orders
            .Where(order => order.Status == OrderStatus.Delivered);

        var totalOrders = await context.Orders.CountAsync();
        var totalSales = await deliveredOrders
            .SumAsync(order => (decimal?)order.TotalAmount) ?? 0;
        var deliveredCount = await deliveredOrders.CountAsync();

        var categorySales = await context.OrderItems
            .AsNoTracking()
            .Where(item =>
                item.Order.Status == OrderStatus.Delivered)
            .GroupBy(item => item.Product.Category.Name)
            .Select(group => new CategorySalesViewModel
            {
                CategoryName = group.Key,
                QuantitySold = group.Sum(item => item.Quantity),
                Revenue = group.Sum(item =>
                    item.UnitPrice * item.Quantity)
            })
            .OrderByDescending(item => item.Revenue)
            .ToListAsync();

        return View(new AdminReportViewModel
        {
            TotalOrders = totalOrders,
            TotalSales = totalSales,
            AverageOrderValue = deliveredCount == 0
                ? 0
                : totalSales / deliveredCount,
            ProductWiseSales = await GetTopProductsAsync(20),
            OrderStatusReport = await GetOrderStatusReportAsync(),
            CategorySales = categorySales
        });
    }

    private async Task<List<TopProductViewModel>>
        GetTopProductsAsync(int take)
    {
        return await context.OrderItems
            .AsNoTracking()
            .Where(item =>
                item.Order.Status == OrderStatus.Delivered)
            .GroupBy(item => item.ProductName)
            .Select(group => new TopProductViewModel
            {
                ProductName = group.Key,
                QuantitySold = group.Sum(item => item.Quantity),
                Revenue = group.Sum(item =>
                    item.UnitPrice * item.Quantity)
            })
            .OrderByDescending(item => item.Revenue)
            .Take(take)
            .ToListAsync();
    }

    private async Task<List<OrderStatusReportViewModel>>
        GetOrderStatusReportAsync()
    {
        var report = await context.Orders
            .AsNoTracking()
            .GroupBy(order => order.Status)
            .Select(group => new OrderStatusReportViewModel
            {
                Status = group.Key,
                Count = group.Count(),
                TotalAmount = group.Sum(order => order.TotalAmount)
            })
            .ToListAsync();

        return Enum.GetValues<OrderStatus>()
            .Select(status =>
                report.FirstOrDefault(item =>
                    item.Status == status) ??
                new OrderStatusReportViewModel
                {
                    Status = status,
                    Count = 0,
                    TotalAmount = 0
                })
            .ToList();
    }

    private async Task<List<SelectListItem>>
        GetCategoryOptionsAsync()
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name)
            .Select(category => new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.Name
            })
            .ToListAsync();
    }

    private async Task ValidateProductFormAsync(
        ProductFormViewModel model,
        int? existingProductId)
    {
        if (model.DiscountPrice.HasValue &&
            model.DiscountPrice.Value >= model.Price)
        {
            ModelState.AddModelError(
                nameof(model.DiscountPrice),
                "Discount price must be less than regular price.");
        }

        if (model.MaximumOrderQuantity <
            model.MinimumOrderQuantity)
        {
            ModelState.AddModelError(
                nameof(model.MaximumOrderQuantity),
                "Maximum quantity cannot be less than minimum quantity.");
        }

        if (model.ExpiryDate.HasValue &&
            model.ExpiryDate.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.ExpiryDate),
                "Expiry date cannot be in the past.");
        }

        var sku = model.Sku.Trim().ToUpperInvariant();

        var skuExists = await context.Products.AnyAsync(product =>
            product.Sku == sku &&
            (!existingProductId.HasValue ||
             product.Id != existingProductId.Value));

        if (skuExists)
        {
            ModelState.AddModelError(
                nameof(model.Sku),
                "This SKU already exists.");
        }

        var categoryExists = await context.Categories
            .AnyAsync(category => category.Id == model.CategoryId);

        if (!categoryExists)
        {
            ModelState.AddModelError(
                nameof(model.CategoryId),
                "Selected category was not found.");
        }
    }

    private async Task<string?> SaveImageAsync(
        IFormFile? imageFile,
        string folder,
        string? existingImageUrl)
    {
        if (imageFile is null || imageFile.Length == 0)
        {
            return existingImageUrl;
        }

        var allowedExtensions = new[]
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        var extension = Path.GetExtension(imageFile.FileName)
            .ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException(
                "Only JPG, JPEG, PNG, and WEBP images are allowed.");
        }

        if (imageFile.Length > 5 * 1024 * 1024)
        {
            throw new InvalidOperationException(
                "Image size cannot exceed 5 MB.");
        }

        var uploadsFolder = Path.Combine(
            environment.WebRootPath,
            "images",
            folder);

        Directory.CreateDirectory(uploadsFolder);

        var fileName =
            $"{Guid.NewGuid():N}{extension}";

        var filePath = Path.Combine(uploadsFolder, fileName);

        await using var stream = new FileStream(
            filePath,
            FileMode.Create);

        await imageFile.CopyToAsync(stream);

        return $"/images/{folder}/{fileName}";
    }

    private async Task<string> CreateUniqueProductSlugAsync(
        string name,
        int? existingProductId)
    {
        var baseSlug = CreateSlug(name);
        var slug = baseSlug;
        var counter = 2;

        while (await context.Products.AnyAsync(product =>
                   product.Slug == slug &&
                   (!existingProductId.HasValue ||
                    product.Id != existingProductId.Value)))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }

        return slug;
    }

    private async Task<string> CreateUniqueCategorySlugAsync(
        string name,
        int? existingCategoryId)
    {
        var baseSlug = CreateSlug(name);
        var slug = baseSlug;
        var counter = 2;

        while (await context.Categories.AnyAsync(category =>
                   category.Slug == slug &&
                   (!existingCategoryId.HasValue ||
                    category.Id != existingCategoryId.Value)))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }

        return slug;
    }

    private static string CreateSlug(string value)
    {
        var normalized = value
            .Trim()
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder();

        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo
                .GetUnicodeCategory(character);

            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 &&
                     builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        return builder.ToString().Trim('-');
    }
}