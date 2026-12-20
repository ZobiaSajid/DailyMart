using DailyMart.Models;

namespace DailyMart.ViewModels;

public class HomeViewModel
{
    public List<Category> Categories { get; set; } = [];

    public List<Product> DailyDeals { get; set; } = [];

    public List<Product> FeaturedProducts { get; set; } = [];

    public List<Product> FreshProducts { get; set; } = [];

    public List<RecipeBundle> RecipeBundles { get; set; } = [];
}