using System.Security.Claims;
using DailyMart.Data;
using DailyMart.Models;
using DailyMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyMart.Controllers;

[Authorize]
public class AccountController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IWebHostEnvironment environment) : Controller
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Profile()
    {
        var user = await userManager.FindByIdAsync(UserId);

        if (user is null)
        {
            return NotFound();
        }

        var profile = await context.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(address => address.UserId == UserId)
            .OrderByDescending(address => address.IsDefault)
            .ThenByDescending(address => address.CreatedAt)
            .ToListAsync();

        var model = new ProfileViewModel
        {
            User = user,
            Profile = profile,
            Addresses = addresses,
            OrderCount = await context.Orders
                .CountAsync(order => order.UserId == UserId),
            WishlistCount = await context.WishlistItems
                .CountAsync(item => item.UserId == UserId),
            WeeklyListItemCount = await context.WeeklyGroceryListItems
                .CountAsync(item =>
                    item.WeeklyGroceryList.UserId == UserId &&
                    item.WeeklyGroceryList.IsActive),
            IsAdmin = await userManager.IsInRoleAsync(user, "Admin")
        };

        return View(model);
    }

    public async Task<IActionResult> EditProfile()
    {
        var user = await userManager.FindByIdAsync(UserId);

        if (user is null)
        {
            return NotFound();
        }

        var profile = await context.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        return View(new EditProfileViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            AlternatePhone = profile?.AlternatePhone,
            DateOfBirth = profile?.DateOfBirth,
            Gender = profile?.Gender,
            HouseholdSize = profile?.HouseholdSize,
            DietaryPreference = profile?.DietaryPreference,
            PreferredDeliverySlot =
                profile?.PreferredDeliverySlot ??
                DeliverySlot.Evening,
            WantsFreshDealAlerts =
                profile?.WantsFreshDealAlerts ?? true,
            ProfileImageUrl = profile?.ProfileImageUrl
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(
        EditProfileViewModel model)
    {
        var user = await userManager.FindByIdAsync(UserId);

        if (user is null)
        {
            return NotFound();
        }

        if (model.DateOfBirth.HasValue &&
            model.DateOfBirth.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.DateOfBirth),
                "Date of birth cannot be in the future.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var profile = await context.CustomerProfiles
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        if (profile is null)
        {
            profile = new CustomerProfile
            {
                UserId = UserId,
                CreatedAt = DateTime.UtcNow
            };

            context.CustomerProfiles.Add(profile);
        }

        string? profileImageUrl;

        try
        {
            profileImageUrl = await SaveProfileImageAsync(
                model.ProfileImageFile,
                profile.ProfileImageUrl);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(
                nameof(model.ProfileImageFile),
                exception.Message);

            model.ProfileImageUrl = profile.ProfileImageUrl;
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();

        var updateResult = await userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            model.ProfileImageUrl = profile.ProfileImageUrl;
            return View(model);
        }

        profile.AlternatePhone = model.AlternatePhone?.Trim();
        profile.DateOfBirth = model.DateOfBirth;
        profile.Gender = model.Gender?.Trim();
        profile.HouseholdSize = model.HouseholdSize ?? 1;
        profile.DietaryPreference =
            model.DietaryPreference?.Trim();
        profile.PreferredDeliverySlot =
            model.PreferredDeliverySlot;
        profile.WantsFreshDealAlerts =
            model.WantsFreshDealAlerts;
        profile.ProfileImageUrl = profileImageUrl;
        profile.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
        await signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Profile updated successfully.";

        return RedirectToAction(nameof(Profile));
    }

    public IActionResult CreateAddress()
    {
        return View("AddressForm", new AddressFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAddress(
        AddressFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("AddressForm", model);
        }

        var hasDefaultAddress = await context.Addresses
            .AnyAsync(address =>
                address.UserId == UserId &&
                address.IsDefault);

        if (model.IsDefault)
        {
            await ClearDefaultAddressesAsync();
        }

        var address = new Address
        {
            UserId = UserId,
            FullName = model.FullName.Trim(),
            Phone = model.Phone.Trim(),
            AddressLine1 = model.AddressLine1.Trim(),
            AddressLine2 = model.AddressLine2?.Trim(),
            Area = model.Area?.Trim(),
            Landmark = model.Landmark?.Trim(),
            City = model.City.Trim(),
            Province = model.Province.Trim(),
            PostalCode = model.PostalCode?.Trim(),
            Country = string.IsNullOrWhiteSpace(model.Country)
                ? "Pakistan"
                : model.Country.Trim(),
            DeliveryInstructions =
                model.DeliveryInstructions?.Trim(),
            IsDefault = model.IsDefault || !hasDefaultAddress,
            CreatedAt = DateTime.UtcNow
        };

        context.Addresses.Add(address);
        await context.SaveChangesAsync();

        TempData["Success"] = "Address added successfully.";

        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> EditAddress(int id)
    {
        var address = await context.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                item.UserId == UserId);

        if (address is null)
        {
            return NotFound();
        }

        return View("AddressForm", new AddressFormViewModel
        {
            Id = address.Id,
            FullName = address.FullName,
            Phone = address.Phone,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            Area = address.Area,
            Landmark = address.Landmark,
            City = address.City,
            Province = address.Province,
            PostalCode = address.PostalCode,
            Country = address.Country,
            DeliveryInstructions = address.DeliveryInstructions,
            IsDefault = address.IsDefault
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAddress(
        AddressFormViewModel model)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(item =>
                item.Id == model.Id &&
                item.UserId == UserId);

        if (address is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("AddressForm", model);
        }

        if (model.IsDefault)
        {
            await ClearDefaultAddressesAsync(model.Id);
        }

        address.FullName = model.FullName.Trim();
        address.Phone = model.Phone.Trim();
        address.AddressLine1 = model.AddressLine1.Trim();
        address.AddressLine2 = model.AddressLine2?.Trim();
        address.Area = model.Area?.Trim();
        address.Landmark = model.Landmark?.Trim();
        address.City = model.City.Trim();
        address.Province = model.Province.Trim();
        address.PostalCode = model.PostalCode?.Trim();
        address.Country = string.IsNullOrWhiteSpace(model.Country)
            ? "Pakistan"
            : model.Country.Trim();
        address.DeliveryInstructions =
            model.DeliveryInstructions?.Trim();
        address.IsDefault = model.IsDefault;

        await context.SaveChangesAsync();

        TempData["Success"] = "Address updated successfully.";

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                item.UserId == UserId);

        if (address is null)
        {
            TempData["Error"] = "Address not found.";
            return RedirectToAction(nameof(Profile));
        }

        var wasDefault = address.IsDefault;

        context.Addresses.Remove(address);
        await context.SaveChangesAsync();

        if (wasDefault)
        {
            var nextAddress = await context.Addresses
                .Where(item => item.UserId == UserId)
                .OrderByDescending(item => item.CreatedAt)
                .FirstOrDefaultAsync();

            if (nextAddress is not null)
            {
                nextAddress.IsDefault = true;
                await context.SaveChangesAsync();
            }
        }

        TempData["Success"] = "Address deleted successfully.";

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                item.UserId == UserId);

        if (address is null)
        {
            TempData["Error"] = "Address not found.";
            return RedirectToAction(nameof(Profile));
        }

        await ClearDefaultAddressesAsync(id);

        address.IsDefault = true;
        await context.SaveChangesAsync();

        TempData["Success"] = "Default address updated.";

        return RedirectToAction(nameof(Profile));
    }

    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByIdAsync(UserId);

        if (user is null)
        {
            return NotFound();
        }

        var result = await userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Password changed successfully.";

        return RedirectToAction(nameof(Profile));
    }

    private async Task ClearDefaultAddressesAsync(
        int? exceptAddressId = null)
    {
        var defaultAddresses = await context.Addresses
            .Where(address =>
                address.UserId == UserId &&
                address.IsDefault &&
                (!exceptAddressId.HasValue ||
                 address.Id != exceptAddressId.Value))
            .ToListAsync();

        foreach (var address in defaultAddresses)
        {
            address.IsDefault = false;
        }

        await context.SaveChangesAsync();
    }

    private async Task<string?> SaveProfileImageAsync(
        IFormFile? imageFile,
        string? existingImageUrl)
    {
        if (imageFile is null || imageFile.Length == 0)
        {
            return existingImageUrl;
        }

        var allowedExtensions = new[]
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        var extension = Path.GetExtension(imageFile.FileName)
            .ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException(
                "Only JPG, JPEG, PNG, and WEBP images are allowed.");
        }

        if (imageFile.Length > 5 * 1024 * 1024)
        {
            throw new InvalidOperationException(
                "Profile picture size cannot exceed 5 MB.");
        }

        var uploadsFolder = Path.Combine(
            environment.WebRootPath,
            "images",
            "profiles");

        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using var stream = new FileStream(
            filePath,
            FileMode.Create);

        await imageFile.CopyToAsync(stream);

        return $"/images/profiles/{fileName}";
    }
}