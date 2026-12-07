using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class RoomsController : Controller
{
    private readonly ApplicationDbContext _context;

    public RoomsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, RoomStatus? status, int? roomTypeId)
    {
        var query = _context.Rooms
            .Include(r => r.RoomType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r => r.RoomNumber.ToLower().Contains(term) ||
                                     (r.Notes != null && r.Notes.ToLower().Contains(term)));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (roomTypeId.HasValue)
        {
            query = query.Where(r => r.RoomTypeId == roomTypeId.Value);
        }

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.RoomTypeId = roomTypeId;
        ViewBag.RoomTypes = new SelectList(await _context.RoomTypes.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", roomTypeId);

        var rooms = await query.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber).ToListAsync();
        return View(rooms);
    }

    public async Task<IActionResult> Details(int id)
    {
        var room = await _context.Rooms
            .Include(r => r.RoomType)
            .Include(r => r.Reservations.OrderByDescending(res => res.CheckInDate).Take(10))
                .ThenInclude(res => res.Customer)
            .Include(r => r.HousekeepingTasks.OrderByDescending(t => t.CreatedAt).Take(10))
            .FirstOrDefaultAsync(r => r.Id == id);

        if (room == null) return NotFound();
        return View(room);
    }

    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Create()
    {
        await PopulateRoomTypesAsync();
        return View(new Room());
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Room room)
    {
        if (await _context.Rooms.AnyAsync(r => r.RoomNumber == room.RoomNumber))
        {
            ModelState.AddModelError(nameof(room.RoomNumber), "A room with this room number already exists.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateRoomTypesAsync(room.RoomTypeId);
            return View(room);
        }

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Room {room.RoomNumber} created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var room = await _context.Rooms.FindAsync(id);
        if (room == null) return NotFound();

        await PopulateRoomTypesAsync(room.RoomTypeId);
        return View(room);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Room room)
    {
        if (id != room.Id) return BadRequest();

        if (await _context.Rooms.AnyAsync(r => r.RoomNumber == room.RoomNumber && r.Id != id))
        {
            ModelState.AddModelError(nameof(room.RoomNumber), "Another room already uses this room number.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateRoomTypesAsync(room.RoomTypeId);
            return View(room);
        }

        _context.Update(room);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Room {room.RoomNumber} updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickStatus(int id, RoomStatus status)
    {
        var room = await _context.Rooms.FindAsync(id);
        if (room == null) return NotFound();

        room.Status = status;
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Room {room.RoomNumber} status changed to {status}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _context.Rooms.Include(r => r.Reservations).FirstOrDefaultAsync(r => r.Id == id);
        if (room == null) return NotFound();

        if (room.Reservations.Any())
        {
            room.IsActive = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Room {room.RoomNumber} has existing reservations and was archived (marked inactive).";
        }
        else
        {
            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Room {room.RoomNumber} deleted.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateRoomTypesAsync(int? selectedId = null)
    {
        var types = await _context.RoomTypes.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
        ViewBag.RoomTypes = new SelectList(types, "Id", "Name", selectedId);
    }
}
