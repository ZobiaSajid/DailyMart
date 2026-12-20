using DailyMart.Models;

namespace DailyMart.ViewModels;

public class CartViewModel
{
    public Cart? Cart { get; set; }

    public decimal Subtotal =>
        Cart?.Items.Sum(item => item.LineTotal) ?? 0;

    public decimal DeliveryFee =>
        Subtotal == 0 || Subtotal >= 2500 ? 0 : 200;

    public decimal PackingFee =>
        Subtotal == 0 ? 0 : 50;

    public decimal Total =>
        Subtotal + DeliveryFee + PackingFee;

    public decimal FreeDeliveryTarget => 2500;

    public decimal AmountForFreeDelivery =>
        Math.Max(0, FreeDeliveryTarget - Subtotal);

    public int FreeDeliveryProgress =>
        Subtotal >= FreeDeliveryTarget
            ? 100
            : (int)Math.Round(
                Subtotal / FreeDeliveryTarget * 100);

    public decimal MinimumOrderAmount => 500;

    public bool MeetsMinimumOrder =>
        Subtotal >= MinimumOrderAmount;
}

public class WishlistViewModel
{
    public List<WishlistItem> Items { get; set; } = [];
}