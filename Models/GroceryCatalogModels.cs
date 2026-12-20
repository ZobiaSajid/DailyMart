using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DailyMart.Models;

public enum ProductUnit
{
    Piece,
    Pack,
    Kilogram,
    Gram,
    Litre,
    Millilitre,
    Dozen,
    Bottle,
    Box
}

public enum FreshnessType
{
    Fresh,
    Frozen,
    Packaged,
    BakeryFresh,
    DairyFresh
}

public class Category
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Slug { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [StringLength(80)]
    public string? IconClass { get; set; }

    [StringLength(20)]
    public string? ThemeColor { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(180)]
    public string Slug { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Brand { get; set; }

    [Required]
    [StringLength(250)]
    public string ShortDescription { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1000000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Range(0.01, 1000000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal? DiscountPrice { get; set; }

    [Range(0, 100000)]
    public int StockQuantity { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public ProductUnit Unit { get; set; } = ProductUnit.Piece;

    [Range(0.01, 100000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitValue { get; set; } = 1;

    [StringLength(50)]
    public string? PackSize { get; set; }

    public FreshnessType Freshness { get; set; } = FreshnessType.Packaged;

    public DateTime? ExpiryDate { get; set; }

    [StringLength(200)]
    public string? StorageInstructions { get; set; }

    [StringLength(500)]
    public string? NutritionInformation { get; set; }

    public bool IsOrganic { get; set; }

    public bool IsLocal { get; set; }

    public bool IsDailyDeal { get; set; }

    public DateTime? DealEndsAt { get; set; }

    [Range(1, 100)]
    public int MinimumOrderQuantity { get; set; } = 1;

    [Range(1, 1000)]
    public int MaximumOrderQuantity { get; set; } = 50;

    public bool IsActive { get; set; } = true;

    public bool IsFeatured { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    [NotMapped]
    public decimal SellingPrice => DiscountPrice ?? Price;

    [NotMapped]
    public bool IsInStock => StockQuantity > 0;

    [NotMapped]
    public bool IsNearExpiry =>
        ExpiryDate.HasValue &&
        ExpiryDate.Value.Date <= DateTime.UtcNow.Date.AddDays(7) &&
        ExpiryDate.Value.Date >= DateTime.UtcNow.Date;

    [NotMapped]
    public bool IsExpired =>
        ExpiryDate.HasValue &&
        ExpiryDate.Value.Date < DateTime.UtcNow.Date;

    [NotMapped]
    public string UnitLabel => Unit switch
    {
        ProductUnit.Piece => $"{UnitValue:0.##} piece",
        ProductUnit.Pack => $"{UnitValue:0.##} pack",
        ProductUnit.Kilogram => $"{UnitValue:0.##} kg",
        ProductUnit.Gram => $"{UnitValue:0.##} g",
        ProductUnit.Litre => $"{UnitValue:0.##} litre",
        ProductUnit.Millilitre => $"{UnitValue:0.##} ml",
        ProductUnit.Dozen => $"{UnitValue:0.##} dozen",
        ProductUnit.Bottle => $"{UnitValue:0.##} bottle",
        ProductUnit.Box => $"{UnitValue:0.##} box",
        _ => $"{UnitValue:0.##} unit"
    };
}