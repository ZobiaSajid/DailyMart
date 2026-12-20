using System.ComponentModel.DataAnnotations;
using DailyMart.Models;

namespace DailyMart.ViewModels;

public class CheckoutItemViewModel
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ProductSlug { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public string UnitLabel { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public SubstitutionPreference SubstitutionPreference { get; set; }

    public string? CustomerNote { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

public class CheckoutViewModel
{
    public List<CheckoutItemViewModel> Items { get; set; } = [];

    public List<Address> SavedAddresses { get; set; } = [];

    public bool IsBuyNow { get; set; }

    public int? BuyNowProductId { get; set; }

    public int? BuyNowQuantity { get; set; }

    public SubstitutionPreference BuyNowSubstitutionPreference { get; set; }

    public string? BuyNowCustomerNote { get; set; }

    [Display(Name = "Saved Address")]
    public int? SelectedAddressId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [Display(Name = "Phone Number")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [StringLength(250, MinimumLength = 5)]
    [Display(Name = "Address Line 1")]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Address Line 2")]
    public string? AddressLine2 { get; set; }

    [StringLength(100)]
    public string? Area { get; set; }

    [StringLength(150)]
    public string? Landmark { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = "Burewala";

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Province { get; set; } = "Punjab";

    [StringLength(20)]
    [Display(Name = "Postal Code")]
    public string? PostalCode { get; set; }

    [StringLength(500)]
    [Display(Name = "Delivery Instructions")]
    public string? DeliveryInstructions { get; set; }

    [Display(Name = "Save this address")]
    public bool SaveAddress { get; set; } = true;

    [Required]
    [Display(Name = "Delivery Date")]
    [DataType(DataType.Date)]
    public DateTime DeliveryDate { get; set; } =
        DateTime.Today.AddDays(1);

    [Required]
    [Display(Name = "Delivery Slot")]
    public DeliverySlot DeliverySlot { get; set; } =
        DeliverySlot.Evening;

    [StringLength(500)]
    [Display(Name = "Order Notes")]
    public string? CustomerNotes { get; set; }

    public decimal Subtotal =>
        Items.Sum(item => item.LineTotal);

    public decimal DeliveryFee =>
        Subtotal == 0 || Subtotal >= 2500 ? 0 : 200;

    public decimal PackingFee =>
        Subtotal == 0 ? 0 : 50;

    public decimal Discount => 0;

    public decimal Total =>
        Subtotal + DeliveryFee + PackingFee - Discount;

    public decimal MinimumOrderAmount => 500;

    public bool MeetsMinimumOrder =>
        Subtotal >= MinimumOrderAmount;
}