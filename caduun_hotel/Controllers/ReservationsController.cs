using System.Security.Claims;
using caduun_hotel.Data;
using caduun_hotel.Models;
using caduun_hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly HotelSettingsService _settingsService;

    public ReservationsController(ApplicationDbContext context, HotelSettingsService settingsService)
    {
        _context = context;
        _settingsService = settingsService;
    }

    public async Task<IActionResult> Index(string? search, ReservationStatus? status)
    {
        var query = _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                r.ReservationCode.ToLower().Contains(term) ||
                (r.Customer != null && (r.Customer.FullName.ToLower().Contains(term) || r.Customer.Phone.ToLower().Contains(term))) ||
                (r.Room != null && r.Room.RoomNumber.ToLower().Contains(term)));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        ViewBag.Search = search;
        ViewBag.Status = status;

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments.OrderByDescending(p => p.PaidAt))
            .Include(r => r.CreatedByUser)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null) return NotFound();
        return View(reservation);
    }

    public async Task<IActionResult> Create(int? roomId, int? customerId)
    {
        var settings = await _settingsService.GetSettingsAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var model = new Reservation
        {
            CheckInDate = today,
            CheckOutDate = today.AddDays(1),
            TaxRate = settings.DefaultTaxRate,
            Status = ReservationStatus.Confirmed,
            RoomId = roomId ?? 0,
            CustomerId = customerId ?? 0
        };

        await PopulateLookupsAsync(model.CustomerId, model.RoomId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Reservation reservation)
    {
        if (reservation.CheckOutDate <= reservation.CheckInDate)
        {
            ModelState.AddModelError(nameof(reservation.CheckOutDate), "Check-out date must be after check-in date.");
        }

        var room = await _context.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Id == reservation.RoomId);
        if (room == null)
        {
            ModelState.AddModelError(nameof(reservation.RoomId), "Selected room was not found.");
        }
        else if (await ReservationHelper.HasOverlappingReservationAsync(_context, reservation.RoomId, reservation.CheckInDate, reservation.CheckOutDate))
        {
            ModelState.AddModelError(nameof(reservation.RoomId), $"Room {room.RoomNumber} already has an overlapping reservation for those dates.");
        }

        ModelState.Remove(nameof(reservation.ReservationCode));
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(reservation.CustomerId, reservation.RoomId);
            return View(reservation);
        }

        var settings = await _settingsService.GetSettingsAsync();
        reservation.ReservationCode = ReservationHelper.GenerateReservationCode();
        reservation.NightlyRate = reservation.NightlyRate > 0 ? reservation.NightlyRate : room!.RoomType!.BaseRatePerNight;
        reservation.TaxRate = reservation.TaxRate >= 0 ? reservation.TaxRate : settings.DefaultTaxRate;
        reservation.CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        reservation.CreatedAt = DateTime.UtcNow;

        if (reservation.Status == ReservationStatus.Confirmed &&
            reservation.CheckInDate == DateOnly.FromDateTime(DateTime.UtcNow) &&
            room!.Status == RoomStatus.Available)
        {
            room.Status = RoomStatus.Reserved;
        }

        _context.Reservations.Add(reservation);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Reservation {reservation.ReservationCode} created.";
        return RedirectToAction(nameof(Details), new { id = reservation.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await _context.Reservations.FindAsync(id);
        if (reservation == null) return NotFound();

        await PopulateLookupsAsync(reservation.CustomerId, reservation.RoomId);
        return View(reservation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Reservation reservation)
    {
        if (id != reservation.Id) return BadRequest();

        var existing = await _context.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (existing == null) return NotFound();

        if (reservation.CheckOutDate <= reservation.CheckInDate)
        {
            ModelState.AddModelError(nameof(reservation.CheckOutDate), "Check-out date must be after check-in date.");
        }

        if (reservation.Status != ReservationStatus.Cancelled &&
            await ReservationHelper.HasOverlappingReservationAsync(_context, reservation.RoomId, reservation.CheckInDate, reservation.CheckOutDate, id))
        {
            ModelState.AddModelError(nameof(reservation.RoomId), "This room already has an overlapping reservation for those dates.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(reservation.CustomerId, reservation.RoomId);
            return View(reservation);
        }

        reservation.ReservationCode = existing.ReservationCode;
        reservation.CreatedAt = existing.CreatedAt;
        reservation.CreatedByUserId = existing.CreatedByUserId;
        reservation.ActualCheckInAt = existing.ActualCheckInAt;
        reservation.ActualCheckOutAt = existing.ActualCheckOutAt;

        _context.Update(reservation);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Reservation {reservation.ReservationCode} updated.";
        return RedirectToAction(nameof(Details), new { id = reservation.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var reservation = await _context.Reservations.Include(r => r.Room).FirstOrDefaultAsync(r => r.Id == id);
        if (reservation == null) return NotFound();

        if (reservation.Status == ReservationStatus.CheckedIn || reservation.Status == ReservationStatus.CheckedOut)
        {
            TempData["Error"] = "Cannot cancel a reservation that is already checked in or checked out.";
            return RedirectToAction(nameof(Details), new { id });
        }

        reservation.Status = ReservationStatus.Cancelled;
        if (reservation.Room != null && reservation.Room.Status == RoomStatus.Reserved)
        {
            reservation.Room.Status = RoomStatus.Available;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Reservation {reservation.ReservationCode} cancelled.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(int? customerId = null, int? roomId = null)
    {
        var customers = await _context.Customers
            .OrderBy(c => c.FullName)
            .Select(c => new { c.Id, Label = $"{c.FullName} ({c.Phone})" })
            .ToListAsync();

        var rooms = await _context.Rooms
            .Include(r => r.RoomType)
            .Where(r => r.IsActive)
            .OrderBy(r => r.RoomNumber)
            .Select(r => new
            {
                r.Id,
                Label = $"Room {r.RoomNumber} - {r.RoomType!.Name} (${r.RoomType.BaseRatePerNight:0.00}/night)",
                Rate = r.RoomType.BaseRatePerNight
            })
            .ToListAsync();

        ViewBag.Customers = new SelectList(customers, "Id", "Label", customerId);
        ViewBag.Rooms = new SelectList(rooms, "Id", "Label", roomId);
        ViewBag.RoomRates = rooms.ToDictionary(r => r.Id, r => r.Rate);
    }
}
