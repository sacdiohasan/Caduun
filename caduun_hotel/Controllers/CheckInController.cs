using System.Security.Claims;
using caduun_hotel.Data;
using caduun_hotel.Models;
using caduun_hotel.Models.ViewModels;
using caduun_hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class CheckInController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly HotelSettingsService _settingsService;

    public CheckInController(ApplicationDbContext context, HotelSettingsService settingsService)
    {
        _context = context;
        _settingsService = settingsService;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                r.ReservationCode.ToLower().Contains(term) ||
                (r.Customer != null && (r.Customer.FullName.ToLower().Contains(term) || r.Customer.Phone.ToLower().Contains(term))) ||
                (r.Room != null && r.Room.RoomNumber.ToLower().Contains(term)));
        }

        ViewBag.Search = search;
        var arrivals = await query.OrderBy(r => r.CheckInDate).ThenBy(r => r.Room!.RoomNumber).ToListAsync();
        return View(arrivals);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Room)
            .Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null) return NotFound();

        if (reservation.Status != ReservationStatus.Confirmed && reservation.Status != ReservationStatus.Pending)
        {
            TempData["Error"] = $"Reservation {reservation.ReservationCode} cannot be checked in from status {reservation.Status}.";
            return RedirectToAction(nameof(Index));
        }

        if (reservation.Room == null || reservation.Room.Status == RoomStatus.Occupied || reservation.Room.Status == RoomStatus.Maintenance)
        {
            TempData["Error"] = $"Room {reservation.Room?.RoomNumber} is currently {reservation.Room?.Status}. Please reassign or clean the room first.";
            return RedirectToAction(nameof(Index));
        }

        reservation.Status = ReservationStatus.CheckedIn;
        reservation.ActualCheckInAt = DateTime.UtcNow;
        reservation.Room.Status = RoomStatus.Occupied;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{reservation.Customer?.FullName} checked into Room {reservation.Room.RoomNumber}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> WalkIn()
    {
        await PopulateWalkInLookupsAsync();
        return View(new WalkInCheckInViewModel
        {
            CheckOutDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WalkIn(WalkInCheckInViewModel model)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (model.CheckOutDate <= today)
        {
            ModelState.AddModelError(nameof(model.CheckOutDate), "Check-out date must be after today.");
        }

        var room = await _context.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Id == model.RoomId);
        if (room == null || room.Status != RoomStatus.Available)
        {
            ModelState.AddModelError(nameof(model.RoomId), "Selected room is not available for walk-in check-in.");
        }
        else if (await ReservationHelper.HasOverlappingReservationAsync(_context, room.Id, today, model.CheckOutDate))
        {
            ModelState.AddModelError(nameof(model.RoomId), $"Room {room.RoomNumber} has an upcoming overlapping reservation.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateWalkInLookupsAsync(model.CustomerId, model.RoomId);
            return View(model);
        }

        var settings = await _settingsService.GetSettingsAsync();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var reservation = new Reservation
        {
            ReservationCode = ReservationHelper.GenerateReservationCode(),
            CustomerId = model.CustomerId,
            RoomId = model.RoomId,
            CheckInDate = today,
            CheckOutDate = model.CheckOutDate,
            ActualCheckInAt = DateTime.UtcNow,
            Adults = model.Adults,
            Children = model.Children,
            NightlyRate = room!.RoomType!.BaseRatePerNight,
            TaxRate = settings.DefaultTaxRate,
            Status = ReservationStatus.CheckedIn,
            SpecialRequests = model.SpecialRequests,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        room.Status = RoomStatus.Occupied;
        _context.Reservations.Add(reservation);
        await _context.SaveChangesAsync();

        if (model.InitialPayment > 0)
        {
            _context.Payments.Add(new Payment
            {
                ReceiptNumber = ReservationHelper.GenerateReceiptNumber(),
                ReservationId = reservation.Id,
                Amount = model.InitialPayment,
                Method = model.PaymentMethod,
                Status = PaymentStatus.Completed,
                PaidAt = DateTime.UtcNow,
                Notes = "Walk-in check-in payment",
                ProcessedByUserId = userId
            });
            await _context.SaveChangesAsync();
        }

        TempData["Success"] = $"Walk-in check-in completed for Room {room.RoomNumber} ({reservation.ReservationCode}).";
        return RedirectToAction("Details", "Reservations", new { id = reservation.Id });
    }

    private async Task PopulateWalkInLookupsAsync(int? customerId = null, int? roomId = null)
    {
        var customers = await _context.Customers
            .OrderBy(c => c.FullName)
            .Select(c => new { c.Id, Label = $"{c.FullName} ({c.Phone})" })
            .ToListAsync();

        var availableRooms = await _context.Rooms
            .Include(r => r.RoomType)
            .Where(r => r.IsActive && r.Status == RoomStatus.Available)
            .OrderBy(r => r.RoomNumber)
            .Select(r => new { r.Id, Label = $"Room {r.RoomNumber} - {r.RoomType!.Name} (${r.RoomType.BaseRatePerNight:0.00}/night)" })
            .ToListAsync();

        ViewBag.Customers = new SelectList(customers, "Id", "Label", customerId);
        ViewBag.AvailableRooms = new SelectList(availableRooms, "Id", "Label", roomId);
    }
}
