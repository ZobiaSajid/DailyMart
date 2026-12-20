using DailyMart.Data;
using DailyMart.Models;
using Microsoft.AspNetCore.Identity;

namespace DailyMart.Services;

public class NotificationService(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager)
{
    public async Task NotifyUserAsync(
        string userId,
        NotificationType type,
        string title,
        string message,
        string? linkUrl = null)
    {
        context.Notifications.Add(new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            LinkUrl = linkUrl,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
    }

    public async Task NotifyAdminsAsync(
        NotificationType type,
        string title,
        string message,
        string? linkUrl = null)
    {
        var admins = await userManager.GetUsersInRoleAsync("Admin");

        foreach (var admin in admins)
        {
            context.Notifications.Add(new Notification
            {
                UserId = admin.Id,
                Type = type,
                Title = title,
                Message = message,
                LinkUrl = linkUrl,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (admins.Count > 0)
        {
            await context.SaveChangesAsync();
        }
    }
}