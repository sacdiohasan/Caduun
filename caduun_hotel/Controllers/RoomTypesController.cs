using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class RoomTypesController : Controller
{
    private readonly ApplicationDbContext _context;

    public RoomTypesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var types = await _context.RoomTypes
            .Include(t => t.Rooms)
            .OrderBy(t => t.BaseRatePerNight)
            .ToListAsync();
        return View(types);
    }

    [Authorize(Roles = "Admin,Manager")]
    public IActionResult Create()
    {
        return View(new RoomType());
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomType roomType)
    {
        if (await _context.RoomTypes.AnyAsync(t => t.Name == roomType.Name))
        {
            ModelState.AddModelError(nameof(roomType.Name), "A room type with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(roomType);
        }

        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Room type '{roomType.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var roomType = await _context.RoomTypes.FindAsync(id);
        if (roomType == null) return NotFound();
        return View(roomType);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomType roomType)
    {
        if (id != roomType.Id) return BadRequest();

        if (await _context.RoomTypes.AnyAsync(t => t.Name == roomType.Name && t.Id != id))
        {
            ModelState.AddModelError(nameof(roomType.Name), "Another room type already uses this name.");
        }

        if (!ModelState.IsValid)
        {
            return View(roomType);
        }

        _context.Update(roomType);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Room type '{roomType.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var roomType = await _context.RoomTypes.Include(t => t.Rooms).FirstOrDefaultAsync(t => t.Id == id);
        if (roomType == null) return NotFound();

        if (roomType.Rooms.Any())
        {
            TempData["Error"] = $"Cannot delete '{roomType.Name}' because {roomType.Rooms.Count} room(s) still use it.";
            return RedirectToAction(nameof(Index));
        }

        _context.RoomTypes.Remove(roomType);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Room type '{roomType.Name}' deleted.";
        return RedirectToAction(nameof(Index));
    }
}
