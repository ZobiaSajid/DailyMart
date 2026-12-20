using DailyMart.Models;

namespace DailyMart.ViewModels;

public class RecipeIndexViewModel
{
    public List<RecipeBundle> Bundles { get; set; } = [];
}

public class RecipeDetailsViewModel
{
    public RecipeBundle Bundle { get; set; } = null!;
}