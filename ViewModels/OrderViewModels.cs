using DailyMart.Models;

namespace DailyMart.ViewModels;

public class OrderIndexViewModel
{
    public List<Order> Orders { get; set; } = [];

    public string? Status { get; set; }
}

public class OrderDetailsViewModel
{
    public Order Order { get; set; } = null!;
}