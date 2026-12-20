using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DailyMart.Models;

public class RecipeBundle
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(180)]
    public string Slug { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [Range(1, 100)]
    public int Servings { get; set; } = 4;

    [Range(1, 1440)]
    public int PreparationMinutes { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public bool IsFeatured { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RecipeBundleItem> Items { get; set; } = [];

    [NotMapped]
    public decimal TotalPrice =>
        Items.Sum(item => item.Product.SellingPrice * item.Quantity);
}

public class RecipeBundleItem
{
    public int Id { get; set; }

    public int RecipeBundleId { get; set; }

    public RecipeBundle RecipeBundle { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    [StringLength(250)]
    public string? IngredientNote { get; set; }
}

public enum NotificationType
{
    OrderPlaced,
    OrderStatusChanged,
    OrderCancelled,
    DeliveryReminder,
    FreshDeal,
    ReviewApproved,
    LowStock,
    NearExpiry,
    General
}

public class Notification
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public NotificationType Type { get; set; } = NotificationType.General;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;

    [StringLength(500)]
    public string? LinkUrl { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReadAt { get; set; }
}