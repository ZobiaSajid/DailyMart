using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DailyMart.Models;

public enum DeliverySlot
{
    Morning,
    Afternoon,
    Evening,
    Night
}

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CustomerProfile? CustomerProfile { get; set; }

    public ICollection<Address> Addresses { get; set; } = [];
}

public class CustomerProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    [Phone]
    [StringLength(30)]
    public string? AlternatePhone { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [StringLength(30)]
    public string? Gender { get; set; }

    [StringLength(500)]
    public string? ProfileImageUrl { get; set; }

    [Range(1, 50)]
    public int HouseholdSize { get; set; } = 1;

    [StringLength(100)]
    public string? DietaryPreference { get; set; }

    public DeliverySlot PreferredDeliverySlot { get; set; } =
        DeliverySlot.Evening;

    public bool WantsFreshDealAlerts { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Address
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(250)]
    public string? AddressLine2 { get; set; }

    [StringLength(100)]
    public string? Area { get; set; }

    [StringLength(150)]
    public string? Landmark { get; set; }

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Province { get; set; } = string.Empty;

    [StringLength(20)]
    public string? PostalCode { get; set; }

    [Required]
    [StringLength(100)]
    public string Country { get; set; } = "Pakistan";

    [StringLength(300)]
    public string? DeliveryInstructions { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}