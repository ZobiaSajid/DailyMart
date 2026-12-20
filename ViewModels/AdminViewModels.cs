using System.ComponentModel.DataAnnotations;
using DailyMart.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DailyMart.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalCustomers { get; set; }

    public int TotalProducts { get; set; }

    public int TotalCategories { get; set; }

    public int TotalOrders { get; set; }

    public int PendingOrders { get; set; }

    public int PackingOrders { get; set; }

    public int OutForDeliveryOrders { get; set; }

    public int DeliveredOrders { get; set; }

    public decimal TotalSales { get; set; }

    public decimal TodaySales { get; set; }

    public List<Order> RecentOrders { get; set; } = [];

    public List<Product> LowStockProducts { get; set; } = [];

    public List<Product> NearExpiryProducts { get; set; } = [];

    public List<TopProductViewModel> TopProducts { get; set; } = [];

    public List<OrderStatusReportViewModel> OrderStatusReport { get; set; } = [];
}

public class TopProductViewModel
{
    public string ProductName { get; set; } = string.Empty;

    public int QuantitySold { get; set; }

    public decimal Revenue { get; set; }
}

public class OrderStatusReportViewModel
{
    public OrderStatus Status { get; set; }

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }
}

public class AdminProductListViewModel
{
    public List<Product> Products { get; set; } = [];

    public string? Search { get; set; }

    public string? Category { get; set; }

    public List<Category> Categories { get; set; } = [];
}

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Brand { get; set; }

    [Required]
    [StringLength(250, MinimumLength = 10)]
    [Display(Name = "Short Description")]
    public string ShortDescription { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 20)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Range(1, 1000000)]
    public decimal Price { get; set; }

    [Range(1, 1000000)]
    [Display(Name = "Discount Price")]
    public decimal? DiscountPrice { get; set; }

    [Required]
    [Range(0, 100000)]
    [Display(Name = "Stock Quantity")]
    public int StockQuantity { get; set; }

    [StringLength(500)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Upload Product Image")]
    public IFormFile? ImageFile { get; set; }

    [Required]
    public ProductUnit Unit { get; set; } = ProductUnit.Piece;

    [Required]
    [Range(0.01, 100000)]
    [Display(Name = "Unit Value")]
    public decimal UnitValue { get; set; } = 1;

    [StringLength(100)]
    [Display(Name = "Pack Size")]
    public string? PackSize { get; set; }

    [Required]
    public FreshnessType Freshness { get; set; } =
        FreshnessType.Packaged;

    [DataType(DataType.Date)]
    [Display(Name = "Expiry Date")]
    public DateTime? ExpiryDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Storage Instructions")]
    public string? StorageInstructions { get; set; }

    [StringLength(1000)]
    [Display(Name = "Nutrition Information")]
    public string? NutritionInformation { get; set; }

    [Display(Name = "Organic Product")]
    public bool IsOrganic { get; set; }

    [Display(Name = "Local Product")]
    public bool IsLocal { get; set; }

    [Display(Name = "Daily Deal")]
    public bool IsDailyDeal { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Deal Ends At")]
    public DateTime? DealEndsAt { get; set; }

    [Required]
    [Range(1, 1000)]
    [Display(Name = "Minimum Order Quantity")]
    public int MinimumOrderQuantity { get; set; } = 1;

    [Required]
    [Range(1, 1000)]
    [Display(Name = "Maximum Order Quantity")]
    public int MaximumOrderQuantity { get; set; } = 20;

    [Display(Name = "Active Product")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Featured Product")]
    public bool IsFeatured { get; set; }

    [Required]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public List<SelectListItem> Categories { get; set; } = [];
}

public class AdminCategoryListViewModel
{
    public List<Category> Categories { get; set; } = [];

    public Dictionary<int, int> ProductCounts { get; set; } = [];
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    [StringLength(500)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Upload Category Image")]
    public IFormFile? ImageFile { get; set; }

    [StringLength(100)]
    [Display(Name = "Bootstrap Icon Class")]
    public string? IconClass { get; set; } = "bi bi-basket";

    [StringLength(30)]
    [Display(Name = "Theme Color")]
    public string? ThemeColor { get; set; } = "#16834a";

    [Range(0, 1000)]
    [Display(Name = "Display Order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active Category")]
    public bool IsActive { get; set; } = true;
}

public class AdminOrderListViewModel
{
    public List<Order> Orders { get; set; } = [];

    public string? Search { get; set; }

    public string? Status { get; set; }
}

public class AdminCustomerViewModel
{
    public string Id { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public DateTime CreatedAt { get; set; }

    public int OrderCount { get; set; }

    public decimal TotalSpent { get; set; }

    public DateTime? LastOrderAt { get; set; }

    public bool IsLockedOut { get; set; }

    public bool IsAdmin { get; set; }
}

public class AdminCustomerListViewModel
{
    public List<AdminCustomerViewModel> Customers { get; set; } = [];

    public string? Search { get; set; }
}

public class AdminReviewListViewModel
{
    public List<Review> Reviews { get; set; } = [];

    public string? Status { get; set; }
}

public class AdminReportViewModel
{
    public int TotalOrders { get; set; }

    public decimal TotalSales { get; set; }

    public decimal AverageOrderValue { get; set; }

    public List<TopProductViewModel> ProductWiseSales { get; set; } = [];

    public List<OrderStatusReportViewModel> OrderStatusReport { get; set; } = [];

    public List<CategorySalesViewModel> CategorySales { get; set; } = [];
}

public class CategorySalesViewModel
{
    public string CategoryName { get; set; } = string.Empty;

    public int QuantitySold { get; set; }

    public decimal Revenue { get; set; }
}