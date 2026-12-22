using System.Security.Claims;
using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public ProfileController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;
        var user = await _context.Users
            .Include(u => u.Profile)
            .Include(u => u.Addresses)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return NotFound();

        var vm = new ProfileDashboardViewModel
        {
            Email = user.Email ?? string.Empty,
            Profile = new ProfileEditViewModel
            {
                FullName = user.Profile?.FullName ?? string.Empty,
                PhoneNumber = user.Profile?.PhoneNumber,
                SecondaryPhone = user.Profile?.SecondaryPhone
            },
            Addresses = user.Addresses.OrderByDescending(a => a.IsDefault).ThenBy(a => a.Label).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(ProfileEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please correct the profile fields.";
            return RedirectToAction(nameof(Index));
        }

        var userId = CurrentUserId;
        var profile = await _context.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        if (profile == null)
        {
            profile = new CustomerProfile { UserId = userId };
            _context.CustomerProfiles.Add(profile);
        }

        profile.FullName = model.FullName.Trim();
        profile.PhoneNumber = model.PhoneNumber?.Trim();
        profile.SecondaryPhone = model.SecondaryPhone?.Trim();
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return NotFound();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult AddAddress() => View("AddressForm", new AddressFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAddress(AddressFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("AddressForm", model);

        var userId = CurrentUserId;
        var existingAddresses = await _context.Addresses.Where(a => a.UserId == userId).ToListAsync();

        if (model.IsDefault || !existingAddresses.Any())
        {
            foreach (var addr in existingAddresses)
                addr.IsDefault = false;
            model.IsDefault = true;
        }

        _context.Addresses.Add(new Address
        {
            UserId = userId,
            Label = model.Label.Trim(),
            RecipientName = model.RecipientName.Trim(),
            Phone = model.Phone.Trim(),
            AddressLine1 = model.AddressLine1.Trim(),
            AddressLine2 = model.AddressLine2?.Trim(),
            City = model.City.Trim(),
            Province = model.Province.Trim(),
            PostalCode = model.PostalCode?.Trim(),
            IsDefault = model.IsDefault
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Delivery address saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditAddress(int id)
    {
        var address = await _context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == CurrentUserId);
        if (address == null)
            return NotFound();

        return View("AddressForm", new AddressFormViewModel
        {
            Id = address.Id,
            Label = address.Label,
            RecipientName = address.RecipientName,
            Phone = address.Phone,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            City = address.City,
            Province = address.Province,
            PostalCode = address.PostalCode,
            IsDefault = address.IsDefault
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAddress(AddressFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("AddressForm", model);

        var userId = CurrentUserId;
        var address = await _context.Addresses.FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == userId);
        if (address == null)
            return NotFound();

        if (model.IsDefault)
        {
            var others = await _context.Addresses.Where(a => a.UserId == userId && a.Id != model.Id).ToListAsync();
            foreach (var other in others) other.IsDefault = false;
        }

        address.Label = model.Label.Trim();
        address.RecipientName = model.RecipientName.Trim();
        address.Phone = model.Phone.Trim();
        address.AddressLine1 = model.AddressLine1.Trim();
        address.AddressLine2 = model.AddressLine2?.Trim();
        address.City = model.City.Trim();
        address.Province = model.Province.Trim();
        address.PostalCode = model.PostalCode?.Trim();
        address.IsDefault = model.IsDefault;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Address updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await _context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == CurrentUserId);
        if (address == null)
            return NotFound();

        _context.Addresses.Remove(address);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Address removed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var userId = CurrentUserId;
        var addresses = await _context.Addresses.Where(a => a.UserId == userId).ToListAsync();
        var target = addresses.FirstOrDefault(a => a.Id == id);
        if (target == null)
            return NotFound();

        foreach (var addr in addresses)
            addr.IsDefault = addr.Id == id;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Default delivery address updated.";
        return RedirectToAction(nameof(Index));
    }
}
