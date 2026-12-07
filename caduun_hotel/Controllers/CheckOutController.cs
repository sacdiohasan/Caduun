using System.Security.Claims;
using caduun_hotel.Data;
using caduun_hotel.Models;
using caduun_hotel.Models.ViewModels;
using caduun_hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class CheckOutController : Controller
{
    private readonly ApplicationDbContext _context;

    public CheckOutController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.Status == ReservationStatus.CheckedIn);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                r.ReservationCode.ToLower().Contains(term) ||
                (r.Customer != null && (r.Customer.FullName.ToLower().Contains(term) || r.Customer.Phone.ToLower().Contains(term))) ||
                (r.Room != null && r.Room.RoomNumber.ToLower().Contains(term)));
        }

        ViewBag.Search = search;
        var activeStays = await query.OrderBy(r => r.CheckOutDate).ThenBy(r => r.Room!.RoomNumber).ToListAsync();
        return View(activeStays);
    }

    [HttpGet]
    public async Task<IActionResult> Process(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null) return NotFound();
        if (reservation.Status != ReservationStatus.CheckedIn)
        {
            TempData["Error"] = "Only checked-in reservations can be checked out.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Reservation = reservation;
        return View(new CheckOutActionViewModel
        {
            ReservationId = reservation.Id,
            ExtraCharges = reservation.ExtraCharges,
            PaymentAmount = reservation.BalanceDue
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Process(CheckOutActionViewModel model)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == model.ReservationId);

        if (reservation == null) return NotFound();
        if (reservation.Status != ReservationStatus.CheckedIn)
        {
            TempData["Error"] = "Reservation is not currently checked in.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Reservation = reservation;
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        reservation.ExtraCharges = model.ExtraCharges;

        if (model.PaymentAmount > 0)
        {
            _context.Payments.Add(new Payment
            {
                ReceiptNumber = ReservationHelper.GenerateReceiptNumber(),
                ReservationId = reservation.Id,
                Amount = model.PaymentAmount,
                Method = model.PaymentMethod,
                Status = PaymentStatus.Completed,
                PaidAt = DateTime.UtcNow,
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? "Check-out settlement" : model.Notes,
                ProcessedByUserId = userId
            });
        }

        reservation.Status = ReservationStatus.CheckedOut;
        reservation.ActualCheckOutAt = DateTime.UtcNow;

        if (reservation.Room != null)
        {
            reservation.Room.Status = RoomStatus.Cleaning;
            _context.HousekeepingTasks.Add(new HousekeepingTask
            {
                RoomId = reservation.Room.Id,
                TaskType = HousekeepingTaskType.TurnoverAfterCheckout,
                Priority = TaskPriority.High,
                Status = HousekeepingStatus.Pending,
                ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Notes = $"Automatic turnover created upon check-out of {reservation.ReservationCode}.",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{reservation.Customer?.FullName} checked out of Room {reservation.Room?.RoomNumber}. Housekeeping turnover task created.";
        return RedirectToAction("Details", "Reservations", new { id = reservation.Id });
    }
}
