using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.Services;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize]
public class CheckoutController(
    ApplicationDbContext context,
    NotificationService notificationService) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var model = await BuildCartCheckoutAsync();

        if (model is null)
        {
            TempData["Error"] = "Your basket is empty.";
            return RedirectToAction("Index", "Cart");
        }

        if (!model.MeetsMinimumOrder)
        {
            TempData["Error"] =
                $"Minimum order amount is Rs. {model.MinimumOrderAmount:N0}.";

            return RedirectToAction("Index", "Cart");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyNow(
        int productId,
        int quantity = 1,
        SubstitutionPreference substitutionPreference =
            SubstitutionPreference.AllowSimilarProduct,
        string? customerNote = null)
    {
        var product = await context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction("Index", "Shop");
        }

        if (product.IsExpired || !product.IsInStock)
        {
            TempData["Error"] =
                $"{product.Name} is not available for ordering.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        quantity = Math.Max(quantity, product.MinimumOrderQuantity);

        var maximumAllowed = Math.Min(
            product.StockQuantity,
            product.MaximumOrderQuantity);

        if (quantity > maximumAllowed)
        {
            TempData["Error"] =
                $"Only {maximumAllowed} units of {product.Name} can be ordered.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        var model = await BuildBaseCheckoutAsync();

        model.IsBuyNow = true;
        model.BuyNowProductId = product.Id;
        model.BuyNowQuantity = quantity;
        model.BuyNowSubstitutionPreference = substitutionPreference;
        model.BuyNowCustomerNote = customerNote;
        model.Items =
        [
            new CheckoutItemViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ProductSlug = product.Slug,
                ImageUrl = product.ImageUrl,
                UnitLabel = product.UnitLabel,
                UnitPrice = product.SellingPrice,
                Quantity = quantity,
                SubstitutionPreference = substitutionPreference,
                CustomerNote = customerNote
            }
        ];

        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        if (model.DeliveryDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.DeliveryDate),
                "Delivery date cannot be in the past.");
        }

        if (model.DeliveryDate.Date > DateTime.Today.AddDays(14))
        {
            ModelState.AddModelError(
                nameof(model.DeliveryDate),
                "Delivery can be scheduled up to 14 days ahead.");
        }

        List<CheckoutItemViewModel> checkoutItems;
        Cart? cart = null;

        if (model.IsBuyNow)
        {
            if (!model.BuyNowProductId.HasValue ||
                !model.BuyNowQuantity.HasValue)
            {
                TempData["Error"] = "Buy Now product information is missing.";
                return RedirectToAction("Index", "Shop");
            }

            var product = await context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(item =>
                    item.Id == model.BuyNowProductId.Value &&
                    item.IsActive);

            if (product is null)
            {
                TempData["Error"] = "Product not found.";
                return RedirectToAction("Index", "Shop");
            }

            checkoutItems =
            [
                new CheckoutItemViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ProductSlug = product.Slug,
                    ImageUrl = product.ImageUrl,
                    UnitLabel = product.UnitLabel,
                    UnitPrice = product.SellingPrice,
                    Quantity = model.BuyNowQuantity.Value,
                    SubstitutionPreference =
                        model.BuyNowSubstitutionPreference,
                    CustomerNote = model.BuyNowCustomerNote
                }
            ];
        }
        else
        {
            cart = await GetCartAsync();

            if (cart is null || !cart.Items.Any())
            {
                TempData["Error"] = "Your basket is empty.";
                return RedirectToAction("Index", "Cart");
            }

            checkoutItems = cart.Items
                .Select(item => new CheckoutItemViewModel
                {
                    ProductId = item.ProductId,
                    ProductName = item.Product.Name,
                    ProductSlug = item.Product.Slug,
                    ImageUrl = item.Product.ImageUrl,
                    UnitLabel = item.Product.UnitLabel,
                    UnitPrice = item.Product.SellingPrice,
                    Quantity = item.Quantity,
                    SubstitutionPreference = item.SubstitutionPreference,
                    CustomerNote = item.CustomerNote
                })
                .ToList();
        }

        model.Items = checkoutItems;

        if (!model.MeetsMinimumOrder)
        {
            ModelState.AddModelError(
                string.Empty,
                $"Minimum order amount is Rs. {model.MinimumOrderAmount:N0}.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCheckoutPageAsync(model);
            return View("Index", model);
        }

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        try
        {
            var productIds = checkoutItems
                .Select(item => item.ProductId)
                .Distinct()
                .ToList();

            var products = await context.Products
                .Where(product => productIds.Contains(product.Id))
                .ToDictionaryAsync(product => product.Id);

            foreach (var item in checkoutItems)
            {
                if (!products.TryGetValue(item.ProductId, out var product) ||
                    !product.IsActive)
                {
                    throw new InvalidOperationException(
                        $"{item.ProductName} is no longer available.");
                }

                if (product.IsExpired)
                {
                    throw new InvalidOperationException(
                        $"{product.Name} has expired and cannot be ordered.");
                }

                var maximumAllowed = Math.Min(
                    product.StockQuantity,
                    product.MaximumOrderQuantity);

                if (item.Quantity < product.MinimumOrderQuantity ||
                    item.Quantity > maximumAllowed)
                {
                    throw new InvalidOperationException(
                        $"Invalid quantity for {product.Name}.");
                }

                item.UnitPrice = product.SellingPrice;
                item.ProductName = product.Name;
                item.ProductSlug = product.Slug;
                item.ImageUrl = product.ImageUrl;
                item.UnitLabel = product.UnitLabel;
            }

            model.Items = checkoutItems;

            Address? savedAddress = null;

            if (model.SelectedAddressId.HasValue)
            {
                savedAddress = await context.Addresses
                    .FirstOrDefaultAsync(address =>
                        address.Id == model.SelectedAddressId.Value &&
                        address.UserId == UserId);

                if (savedAddress is null)
                {
                    throw new InvalidOperationException(
                        "Selected address was not found.");
                }

                model.FullName = savedAddress.FullName;
                model.Phone = savedAddress.Phone;
                model.AddressLine1 = savedAddress.AddressLine1;
                model.AddressLine2 = savedAddress.AddressLine2;
                model.Area = savedAddress.Area;
                model.Landmark = savedAddress.Landmark;
                model.City = savedAddress.City;
                model.Province = savedAddress.Province;
                model.PostalCode = savedAddress.PostalCode;

                if (string.IsNullOrWhiteSpace(model.DeliveryInstructions))
                {
                    model.DeliveryInstructions =
                        savedAddress.DeliveryInstructions;
                }
            }
            else if (model.SaveAddress)
            {
                var hasDefaultAddress = await context.Addresses
                    .AnyAsync(address =>
                        address.UserId == UserId &&
                        address.IsDefault);

                savedAddress = new Address
                {
                    UserId = UserId,
                    FullName = model.FullName.Trim(),
                    Phone = model.Phone.Trim(),
                    AddressLine1 = model.AddressLine1.Trim(),
                    AddressLine2 = model.AddressLine2?.Trim(),
                    Area = model.Area?.Trim(),
                    Landmark = model.Landmark?.Trim(),
                    City = model.City.Trim(),
                    Province = model.Province.Trim(),
                    PostalCode = model.PostalCode?.Trim(),
                    Country = "Pakistan",
                    DeliveryInstructions =
                        model.DeliveryInstructions?.Trim(),
                    IsDefault = !hasDefaultAddress,
                    CreatedAt = DateTime.UtcNow
                };

                context.Addresses.Add(savedAddress);
                await context.SaveChangesAsync();
            }

            var order = new Order
            {
                OrderNumber =
         $"TMP-{Guid.NewGuid():N}"[..24],
                UserId = UserId,
                AddressId = savedAddress?.Id,
                CustomerName = model.FullName.Trim(),
                Phone = model.Phone.Trim(),
                CustomerPhone = model.Phone.Trim(),
                DeliveryAddress =
         $"{model.AddressLine1.Trim()}, {model.City.Trim()}, {model.Province.Trim()}",
                DeliveryAddressLine1 = model.AddressLine1.Trim(),
                DeliveryAddressLine2 = model.AddressLine2?.Trim(),
                Area = model.Area?.Trim(),
                Landmark = model.Landmark?.Trim(),
                City = model.City.Trim(),
                Province = model.Province.Trim(),
                PostalCode = model.PostalCode?.Trim(),
                DeliveryDate = model.DeliveryDate.Date,
                DeliverySlot = model.DeliverySlot,
                Subtotal = model.Subtotal,
                DeliveryFee = model.DeliveryFee,
                PackingFee = model.PackingFee,
                Discount = model.Discount,
                TotalAmount = model.Total,
                Status = OrderStatus.Pending,
                CustomerNotes = model.CustomerNotes?.Trim(),
                DeliveryInstructions =
         model.DeliveryInstructions?.Trim(),
                PlacedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            foreach (var item in checkoutItems)
            {
                var product = products[item.ProductId];

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ProductSku = product.Sku,
                    ProductImageUrl = product.ImageUrl,
                    UnitLabel = product.UnitLabel,
                    UnitPrice = product.SellingPrice,
                    Quantity = item.Quantity,
                    SubstitutionPreference =
                        item.SubstitutionPreference,
                    CustomerNote = item.CustomerNote
                });

                product.StockQuantity -= item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;
            }

            order.Payment = new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Pending,
                Amount = order.TotalAmount,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.Orders.Add(order);
            await context.SaveChangesAsync();

            order.OrderNumber =
                $"DM-{DateTime.UtcNow:yyyyMMdd}-{order.Id:D4}";

            if (!model.IsBuyNow && cart is not null)
            {
                context.CartItems.RemoveRange(cart.Items);
                cart.UpdatedAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            await notificationService.NotifyAdminsAsync(
                NotificationType.OrderPlaced,
                "New Grocery Order Placed",
                $"Order {order.OrderNumber} was placed for Rs. {order.TotalAmount:N0}. Delivery: {order.DeliveryDate:dd MMM yyyy}, {order.DeliverySlot}.",
                $"/Admin/Orders?search={order.OrderNumber}");

            await notificationService.NotifyUserAsync(
                UserId,
                NotificationType.OrderPlaced,
                "Order Placed Successfully",
                $"Your DailyMart order {order.OrderNumber} has been placed. Delivery is scheduled for {order.DeliveryDate:dd MMM yyyy}, {order.DeliverySlot}.",
                $"/Orders/Details/{order.Id}");

            TempData["Success"] =
                $"Order {order.OrderNumber} placed successfully.";

            return RedirectToAction(
                "Details",
                "Orders",
                new { id = order.Id });
        }
        catch (InvalidOperationException exception)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateCheckoutPageAsync(model);

            return View("Index", model);
        }
    }

    private async Task<CheckoutViewModel?> BuildCartCheckoutAsync()
    {
        var cart = await GetCartAsync();

        if (cart is null || !cart.Items.Any())
        {
            return null;
        }

        var model = await BuildBaseCheckoutAsync();

        model.Items = cart.Items
            .Select(item => new CheckoutItemViewModel
            {
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                ProductSlug = item.Product.Slug,
                ImageUrl = item.Product.ImageUrl,
                UnitLabel = item.Product.UnitLabel,
                UnitPrice = item.Product.SellingPrice,
                Quantity = item.Quantity,
                SubstitutionPreference = item.SubstitutionPreference,
                CustomerNote = item.CustomerNote
            })
            .ToList();

        return model;
    }

    private async Task<CheckoutViewModel> BuildBaseCheckoutAsync()
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == UserId);

        var profile = await context.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(address => address.UserId == UserId)
            .OrderByDescending(address => address.IsDefault)
            .ThenByDescending(address => address.CreatedAt)
            .ToListAsync();

        var defaultAddress = addresses
            .FirstOrDefault(address => address.IsDefault);

        var model = new CheckoutViewModel
        {
            SavedAddresses = addresses,
            SelectedAddressId = defaultAddress?.Id,
            FullName = defaultAddress?.FullName ??
                       user?.FullName ??
                       string.Empty,
            Phone = defaultAddress?.Phone ??
                    user?.PhoneNumber ??
                    string.Empty,
            AddressLine1 = defaultAddress?.AddressLine1 ??
                           string.Empty,
            AddressLine2 = defaultAddress?.AddressLine2,
            Area = defaultAddress?.Area,
            Landmark = defaultAddress?.Landmark,
            City = defaultAddress?.City ?? "Burewala",
            Province = defaultAddress?.Province ?? "Punjab",
            PostalCode = defaultAddress?.PostalCode,
            DeliveryInstructions =
                defaultAddress?.DeliveryInstructions,
            DeliveryDate = DateTime.Today.AddDays(1),
            DeliverySlot =
                profile?.PreferredDeliverySlot ??
                DeliverySlot.Evening
        };

        return model;
    }

    private async Task PopulateCheckoutPageAsync(
        CheckoutViewModel model)
    {
        model.SavedAddresses = await context.Addresses
            .AsNoTracking()
            .Where(address => address.UserId == UserId)
            .OrderByDescending(address => address.IsDefault)
            .ThenByDescending(address => address.CreatedAt)
            .ToListAsync();
    }

    private async Task<Cart?> GetCartAsync()
    {
        return await context.Carts
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(cart => cart.UserId == UserId);
    }
}