using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class SettingsController : Controller
{
    private readonly ApplicationDbContext _context;

    public SettingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var settings = await _context.HotelSettings.FirstOrDefaultAsync()
                       ?? new HotelSetting();
        return View(settings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(HotelSetting model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _context.HotelSettings.FirstOrDefaultAsync();
        if (existing == null)
        {
            model.UpdatedAt = DateTime.UtcNow;
            _context.HotelSettings.Add(model);
        }
        else
        {
            existing.HotelName = model.HotelName;
            existing.Tagline = model.Tagline;
            existing.Email = model.Email;
            existing.Phone = model.Phone;
            existing.Address = model.Address;
            existing.CurrencySymbol = model.CurrencySymbol;
            existing.CurrencyCode = model.CurrencyCode;
            existing.DefaultTaxRate = model.DefaultTaxRate;
            existing.DefaultCheckInTime = model.DefaultCheckInTime;
            existing.DefaultCheckOutTime = model.DefaultCheckOutTime;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Hotel settings saved successfully.";
        return RedirectToAction(nameof(Index));
    }
}
