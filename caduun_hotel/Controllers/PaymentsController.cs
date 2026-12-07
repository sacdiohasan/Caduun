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
public class PaymentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly HotelSettingsService _settingsService;

    public PaymentsController(ApplicationDbContext context, HotelSettingsService settingsService)
    {
        _context = context;
        _settingsService = settingsService;
    }

    public async Task<IActionResult> Index(string? search, PaymentMethod? method, PaymentStatus? status)
    {
        var query = _context.Payments
            .Include(p => p.Reservation).ThenInclude(r => r!.Customer)
            .Include(p => p.Reservation).ThenInclude(r => r!.Room)
            .Include(p => p.ProcessedByUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.ReceiptNumber.ToLower().Contains(term) ||
                (p.ReferenceNumber != null && p.ReferenceNumber.ToLower().Contains(term)) ||
                (p.Reservation != null && (p.Reservation.ReservationCode.ToLower().Contains(term) ||
                    (p.Reservation.Customer != null && p.Reservation.Customer.FullName.ToLower().Contains(term)))));
        }

        if (method.HasValue)
        {
            query = query.Where(p => p.Method == method.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        var payments = await query.OrderByDescending(p => p.PaidAt).ToListAsync();
        ViewBag.Search = search;
        ViewBag.Method = method;
        ViewBag.Status = status;
        ViewBag.TotalCollected = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
        ViewBag.CurrencySymbol = (await _settingsService.GetSettingsAsync()).CurrencySymbol;

        return View(payments);
    }

    public async Task<IActionResult> Create(int? reservationId)
    {
        var payment = new Payment();
        if (reservationId.HasValue)
        {
            var res = await _context.Reservations
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.Id == reservationId.Value);
            if (res != null)
            {
                payment.ReservationId = res.Id;
                payment.Amount = res.BalanceDue > 0 ? res.BalanceDue : res.TotalAmount;
            }
        }

        await PopulateReservationsAsync(payment.ReservationId);
        return View(payment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Payment payment)
    {
        ModelState.Remove(nameof(payment.ReceiptNumber));
        if (!ModelState.IsValid)
        {
            await PopulateReservationsAsync(payment.ReservationId);
            return View(payment);
        }

        payment.ReceiptNumber = ReservationHelper.GenerateReceiptNumber();
        payment.PaidAt = DateTime.UtcNow;
        payment.ProcessedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Payment {payment.ReceiptNumber} recorded.";
        return RedirectToAction(nameof(Receipt), new { id = payment.Id });
    }

    public async Task<IActionResult> Receipt(int id)
    {
        var payment = await _context.Payments
            .Include(p => p.Reservation).ThenInclude(r => r!.Customer)
            .Include(p => p.Reservation).ThenInclude(r => r!.Room).ThenInclude(rm => rm!.RoomType)
            .Include(p => p.Reservation).ThenInclude(r => r!.Payments)
            .Include(p => p.ProcessedByUser)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payment == null) return NotFound();

        ViewBag.Settings = await _settingsService.GetSettingsAsync();
        return View(payment);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Refund(int id)
    {
        var payment = await _context.Payments.FindAsync(id);
        if (payment == null) return NotFound();

        payment.Status = PaymentStatus.Refunded;
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Payment {payment.ReceiptNumber} marked as Refunded.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateReservationsAsync(int? selectedId = null)
    {
        var list = await _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .Include(r => r.Payments)
            .Where(r => r.Status != ReservationStatus.Cancelled)
            .OrderByDescending(r => r.CreatedAt)
            .Take(100)
            .ToListAsync();

        var items = list.Select(r => new
        {
            r.Id,
            Label = $"{r.ReservationCode} - {r.Customer?.FullName} (Room {r.Room?.RoomNumber}) | Due: ${r.BalanceDue:0.00}"
        });

        ViewBag.Reservations = new SelectList(items, "Id", "Label", selectedId);
    }
}
