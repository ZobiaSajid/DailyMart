using System.ComponentModel.DataAnnotations;
using DailyMart.Models;

namespace DailyMart.ViewModels;

public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = null!;

    public CustomerProfile? Profile { get; set; }

    public List<Address> Addresses { get; set; } = [];

    public int OrderCount { get; set; }

    public int WishlistCount { get; set; }

    public int WeeklyListItemCount { get; set; }

    public bool IsAdmin { get; set; }
}

public class EditProfileViewModel
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Phone]
    [Display(Name = "Alternate Phone")]
    public string? AlternatePhone { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(30)]
    public string? Gender { get; set; }

    [Range(1, 50)]
    [Display(Name = "Household Size")]
    public int? HouseholdSize { get; set; }

    [StringLength(100)]
    [Display(Name = "Dietary Preference")]
    public string? DietaryPreference { get; set; }

    [Display(Name = "Preferred Delivery Slot")]
    public DeliverySlot PreferredDeliverySlot { get; set; } =
        DeliverySlot.Evening;

    [Display(Name = "Fresh Deal Alerts")]
    public bool WantsFreshDealAlerts { get; set; } = true;

    public string? ProfileImageUrl { get; set; }

    [Display(Name = "Choose Profile Picture")]
    public IFormFile? ProfileImageFile { get; set; }
}

public class AddressFormViewModel
{
    public int Id { get; set; }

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

    [StringLength(100)]
    public string Country { get; set; } = "Pakistan";

    [StringLength(500)]
    [Display(Name = "Delivery Instructions")]
    public string? DeliveryInstructions { get; set; }

    [Display(Name = "Set as Default Address")]
    public bool IsDefault { get; set; }
}

public class ChangePasswordViewModel
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(
        100,
        ErrorMessage = "The {0} must be at least {2} characters long.",
        MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    [Compare(
        nameof(NewPassword),
        ErrorMessage = "The new password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}