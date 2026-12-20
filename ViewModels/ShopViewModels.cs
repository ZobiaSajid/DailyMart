using DailyMart.Models;

namespace DailyMart.ViewModels;

public class ShopViewModel
{
    public List<Product> Products { get; set; } = [];

    public List<Category> Categories { get; set; } = [];

    public string? Search { get; set; }

    public string? Category { get; set; }

    public string Sort { get; set; } = "featured";

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool InStockOnly { get; set; }

    public bool DealsOnly { get; set; }

    public bool FreshOnly { get; set; }

    public bool OrganicOnly { get; set; }

    public bool LocalOnly { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 12;

    public int TotalProducts { get; set; }

    public int TotalPages =>
        TotalProducts == 0
            ? 1
            : (int)Math.Ceiling(
                TotalProducts / (double)PageSize);
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;

    public List<Product> RelatedProducts { get; set; } = [];

    public List<Review> Reviews { get; set; } = [];

    public bool CanReview { get; set; }

    public bool HasReviewed { get; set; }

    public double AverageRating =>
        Reviews.Count == 0
            ? 0
            : Reviews.Average(review => review.Rating);

    public double AverageFreshnessRating =>
        Reviews.Count == 0
            ? 0
            : Reviews.Average(review => review.FreshnessRating);
}