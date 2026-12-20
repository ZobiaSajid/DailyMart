using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DailyMart.Models;

public enum SubstitutionPreference
{
    AllowSimilarProduct,
    CallBeforeSubstitution,
    DoNotSubstitute
}

public class Cart
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> Items { get; set; } = [];

    [NotMapped]
    public decimal Subtotal => Items.Sum(item => item.LineTotal);

    [NotMapped]
    public int TotalQuantity => Items.Sum(item => item.Quantity);
}

public class CartItem
{
    public int Id { get; set; }

    public int CartId { get; set; }

    public Cart Cart { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    public SubstitutionPreference SubstitutionPreference { get; set; } =
        SubstitutionPreference.CallBeforeSubstitution;

    [StringLength(250)]
    public string? CustomerNote { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public decimal LineTotal => UnitPrice * Quantity;
}

public class WishlistItem
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Range(1, 5)]
    public int Priority { get; set; } = 3;

    public bool NotifyWhenOnSale { get; set; } = true;

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class WeeklyGroceryList
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = "My Weekly Groceries";

    public DayOfWeek PreferredShoppingDay { get; set; } = DayOfWeek.Saturday;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WeeklyGroceryListItem> Items { get; set; } = [];
}

public class WeeklyGroceryListItem
{
    public int Id { get; set; }

    public int WeeklyGroceryListId { get; set; }

    public WeeklyGroceryList WeeklyGroceryList { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    [StringLength(250)]
    public string? Note { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    [Range(1, 5)]
    public int Rating { get; set; }

    [Range(1, 5)]
    public int FreshnessRating { get; set; }

    [Required]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public bool IsApproved { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}