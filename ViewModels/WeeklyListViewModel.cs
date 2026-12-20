using DailyMart.Models;

namespace DailyMart.ViewModels;

public class WeeklyListViewModel
{
    public WeeklyGroceryList? WeeklyList { get; set; }

    public List<Product> SuggestedProducts { get; set; } = [];

    public decimal EstimatedTotal =>
        WeeklyList?.Items.Sum(item =>
            item.Product.SellingPrice * item.Quantity) ?? 0;
}