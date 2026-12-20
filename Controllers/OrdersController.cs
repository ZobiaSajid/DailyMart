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
public class OrdersController(
    ApplicationDbContext context,
    NotificationService notificationService) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(string? status)
    {
        var query = context.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Payment)
            .Where(order => order.UserId == UserId);

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<OrderStatus>(
                status,
                ignoreCase: true,
                out var parsedStatus))
        {
            query = query.Where(order =>
                order.Status == parsedStatus);
        }

        var orders = await query
            .OrderByDescending(order => order.PlacedAt)
            .ToListAsync();

        return View(new OrderIndexViewModel
        {
            Orders = orders,
            Status = status
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Payment)
            .Include(order => order.User)
            .FirstOrDefaultAsync(order =>
                order.Id == id &&
                (order.UserId == UserId ||
                 User.IsInRole("Admin")));

        if (order is null)
        {
            return NotFound();
        }

        return View(new OrderDetailsViewModel
        {
            Order = order
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await context.Orders
            .Include(order => order.Items)
            .Include(order => order.Payment)
            .FirstOrDefaultAsync(order =>
                order.Id == id &&
                order.UserId == UserId);

        if (order is null)
        {
            TempData["Error"] = "Order not found.";
            return RedirectToAction(nameof(Index));
        }

        if (order.Status is not (
                OrderStatus.Pending or
                OrderStatus.Confirmed))
        {
            TempData["Error"] =
                "Only pending or confirmed orders can be cancelled.";

            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        try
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

            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = DateTime.UtcNow;
            order.UpdatedAt = DateTime.UtcNow;

            if (order.Payment is not null)
            {
                order.Payment.Status =
                    order.Payment.Status == PaymentStatus.Paid
                        ? PaymentStatus.Refunded
                        : PaymentStatus.Failed;

                order.Payment.UpdatedAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        await notificationService.NotifyAdminsAsync(
            NotificationType.OrderCancelled,
            "Grocery Order Cancelled",
            $"Customer cancelled order {order.OrderNumber}. Stock has been restored.",
            $"/Admin/Orders?search={order.OrderNumber}");

        await notificationService.NotifyUserAsync(
            UserId,
            NotificationType.OrderCancelled,
            "Order Cancelled",
            $"Your DailyMart order {order.OrderNumber} has been cancelled.",
            $"/Orders/Details/{order.Id}");

        TempData["Success"] =
            $"Order {order.OrderNumber} cancelled successfully.";

        return RedirectToAction(nameof(Details), new { id });
    }
}