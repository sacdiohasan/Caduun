using System.Text;
using caduun_hotel.Data;
using caduun_hotel.Models;
using caduun_hotel.Models.ViewModels;
using caduun_hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly HotelSettingsService _settingsService;

    public ReportsController(ApplicationDbContext context, HotelSettingsService settingsService)
    {
        _context = context;
        _settingsService = settingsService;
    }

    public async Task<IActionResult> Index(DateOnly? startDate, DateOnly? endDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = startDate ?? today.AddDays(-30);
        var end = endDate ?? today;
        if (end < start) (start, end) = (end, start);

        var vm = await BuildReportAsync(start, end);
        return View(vm);
    }

    public async Task<IActionResult> ExportCsv(DateOnly? startDate, DateOnly? endDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = startDate ?? today.AddDays(-30);
        var end = endDate ?? today;
        if (end < start) (start, end) = (end, start);

        var vm = await BuildReportAsync(start, end);

        var sb = new StringBuilder();
        sb.AppendLine("ReservationCode,Guest,Room,RoomType,CheckIn,CheckOut,Nights,Status,TotalAmount,PaidAmount,BalanceDue");
        foreach (var r in vm.Reservations)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(r.ReservationCode),
                EscapeCsv(r.Customer?.FullName ?? ""),
                EscapeCsv(r.Room?.RoomNumber ?? ""),
                EscapeCsv(r.Room?.RoomType?.Name ?? ""),
                r.CheckInDate.ToString("yyyy-MM-dd"),
                r.CheckOutDate.ToString("yyyy-MM-dd"),
                r.Nights,
                r.Status,
                r.TotalAmount.ToString("0.00"),
                r.PaidAmount.ToString("0.00"),
                r.BalanceDue.ToString("0.00")));
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"caduun-hotel-report-{start:yyyyMMdd}-{end:yyyyMMdd}.csv");
    }

    private async Task<ReportsViewModel> BuildReportAsync(DateOnly start, DateOnly end)
    {
        var settings = await _settingsService.GetSettingsAsync();
        var startUtc = DateTime.SpecifyKind(start.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(end.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var payments = await _context.Payments
            .Where(p => p.PaidAt >= startUtc && p.PaidAt < endUtc)
            .ToListAsync();

        var reservations = await _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.CheckInDate <= end && r.CheckOutDate >= start)
            .OrderByDescending(r => r.CheckInDate)
            .ToListAsync();

        var totalRooms = await _context.Rooms.CountAsync(r => r.IsActive);
        var periodDays = Math.Max(1, end.DayNumber - start.DayNumber + 1);
        var totalAvailableRoomNights = totalRooms * periodDays;

        var activeBookings = reservations.Where(r => r.Status != ReservationStatus.Cancelled).ToList();
        var bookedNights = activeBookings.Sum(r =>
        {
            var overlapStart = r.CheckInDate > start ? r.CheckInDate : start;
            var overlapEnd = r.CheckOutDate < end.AddDays(1) ? r.CheckOutDate : end.AddDays(1);
            return Math.Max(0, overlapEnd.DayNumber - overlapStart.DayNumber);
        });

        var completedRevenue = payments.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.Amount);
        var refunds = payments.Where(p => p.Status == PaymentStatus.Refunded).Sum(p => p.Amount);

        var housekeepingTasks = await _context.HousekeepingTasks
            .Where(t => t.ScheduledDate >= start && t.ScheduledDate <= end)
            .ToListAsync();

        var byMethod = payments
            .Where(p => p.Status == PaymentStatus.Completed)
            .GroupBy(p => p.Method)
            .Select(g => new RevenueByMethodItem
            {
                Method = g.Key,
                TransactionCount = g.Count(),
                TotalAmount = g.Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var byRoomType = activeBookings
            .GroupBy(r => r.Room?.RoomType?.Name ?? "Unknown")
            .Select(g => new RevenueByRoomTypeItem
            {
                RoomTypeName = g.Key,
                BookingCount = g.Count(),
                TotalNights = g.Sum(x => x.Nights),
                GrossAmount = g.Sum(x => x.TotalAmount)
            })
            .OrderByDescending(x => x.GrossAmount)
            .ToList();

        var adr = bookedNights > 0
            ? Math.Round(activeBookings.Sum(r => r.RoomSubtotal) / Math.Max(1, activeBookings.Sum(r => r.Nights)), 2)
            : 0m;

        var revPar = totalAvailableRoomNights > 0
            ? Math.Round(completedRevenue / totalAvailableRoomNights, 2)
            : 0m;

        return new ReportsViewModel
        {
            StartDate = start,
            EndDate = end,
            CurrencySymbol = settings.CurrencySymbol,
            TotalRevenue = completedRevenue,
            TotalRefunds = refunds,
            TotalReservations = reservations.Count,
            CheckedInCount = reservations.Count(r => r.Status == ReservationStatus.CheckedIn),
            CheckedOutCount = reservations.Count(r => r.Status == ReservationStatus.CheckedOut),
            CancelledCount = reservations.Count(r => r.Status == ReservationStatus.Cancelled),
            TotalRooms = totalRooms,
            AverageDailyRate = adr,
            RevPar = revPar,
            PeriodOccupancyRate = totalAvailableRoomNights > 0
                ? Math.Round((double)bookedNights / totalAvailableRoomNights * 100, 1)
                : 0,
            HousekeepingCompleted = housekeepingTasks.Count(t => t.Status is HousekeepingStatus.Completed or HousekeepingStatus.Verified),
            HousekeepingPending = housekeepingTasks.Count(t => t.Status is HousekeepingStatus.Pending or HousekeepingStatus.InProgress),
            RevenueByMethod = byMethod,
            RevenueByRoomType = byRoomType,
            Reservations = reservations
        };
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
