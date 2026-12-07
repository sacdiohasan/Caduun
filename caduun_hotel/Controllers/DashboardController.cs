using caduun_hotel.Data;
using caduun_hotel.Models;
using caduun_hotel.Models.ViewModels;
using caduun_hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly HotelSettingsService _settingsService;

    public DashboardController(ApplicationDbContext context, HotelSettingsService settingsService)
    {
        _context = context;
        _settingsService = settingsService;
    }

    public async Task<IActionResult> Index()
    {
        var settings = await _settingsService.GetSettingsAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var utcTodayStart = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        var monthStart = new DateTime(utcTodayStart.Year, utcTodayStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var rooms = await _context.Rooms
            .Include(r => r.RoomType)
            .Where(r => r.IsActive)
            .OrderBy(r => r.RoomNumber)
            .ToListAsync();

        var activeReservations = await _context.Reservations
            .Include(r => r.Customer)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.CheckedOut)
            .ToListAsync();

        var todayArrivals = activeReservations
            .Where(r => r.CheckInDate == today && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending))
            .OrderBy(r => r.Room?.RoomNumber)
            .ToList();

        var todayDepartures = activeReservations
            .Where(r => r.CheckOutDate <= today && r.Status == ReservationStatus.CheckedIn)
            .OrderBy(r => r.CheckOutDate)
            .ToList();

        var completedPayments = await _context.Payments
            .Where(p => p.Status == PaymentStatus.Completed)
            .ToListAsync();

        var recentPayments = await _context.Payments
            .Include(p => p.Reservation).ThenInclude(r => r!.Customer)
            .Include(p => p.Reservation).ThenInclude(r => r!.Room)
            .OrderByDescending(p => p.PaidAt)
            .Take(6)
            .ToListAsync();

        var priorityTasks = await _context.HousekeepingTasks
            .Include(t => t.Room)
            .Include(t => t.AssignedToUser)
            .Where(t => t.Status == HousekeepingStatus.Pending || t.Status == HousekeepingStatus.InProgress)
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.ScheduledDate)
            .Take(6)
            .ToListAsync();

        // Last 7 days revenue chart
        var revenueLabels = new List<string>();
        var revenueValues = new List<decimal>();
        for (int i = 6; i >= 0; i--)
        {
            var day = utcTodayStart.AddDays(-i);
            var nextDay = day.AddDays(1);
            revenueLabels.Add(day.ToString("MMM dd"));
            revenueValues.Add(completedPayments
                .Where(p => p.PaidAt >= day && p.PaidAt < nextDay)
                .Sum(p => p.Amount));
        }

        var vm = new DashboardViewModel
        {
            HotelName = settings.HotelName,
            CurrencySymbol = settings.CurrencySymbol,
            TotalRooms = rooms.Count,
            AvailableRooms = rooms.Count(r => r.Status == RoomStatus.Available),
            OccupiedRooms = rooms.Count(r => r.Status == RoomStatus.Occupied),
            ReservedRooms = rooms.Count(r => r.Status == RoomStatus.Reserved),
            CleaningRooms = rooms.Count(r => r.Status == RoomStatus.Cleaning),
            MaintenanceRooms = rooms.Count(r => r.Status == RoomStatus.Maintenance),
            TodayCheckInsCount = todayArrivals.Count,
            TodayCheckOutsCount = todayDepartures.Count,
            ActiveReservationsCount = activeReservations.Count,
            TotalCustomersCount = await _context.Customers.CountAsync(),
            PendingHousekeepingCount = await _context.HousekeepingTasks
                .CountAsync(t => t.Status == HousekeepingStatus.Pending || t.Status == HousekeepingStatus.InProgress),
            TodayRevenue = completedPayments.Where(p => p.PaidAt >= utcTodayStart).Sum(p => p.Amount),
            MonthlyRevenue = completedPayments.Where(p => p.PaidAt >= monthStart).Sum(p => p.Amount),
            OutstandingBalance = activeReservations.Sum(r => r.BalanceDue),
            Rooms = rooms,
            TodayArrivals = todayArrivals,
            TodayDepartures = todayDepartures,
            RecentPayments = recentPayments,
            PriorityTasks = priorityTasks,
            RevenueChartLabels = revenueLabels,
            RevenueChartValues = revenueValues,
            RoomStatusLabels = new List<string> { "Available", "Occupied", "Reserved", "Cleaning", "Maintenance" },
            RoomStatusCounts = new List<int>
            {
                rooms.Count(r => r.Status == RoomStatus.Available),
                rooms.Count(r => r.Status == RoomStatus.Occupied),
                rooms.Count(r => r.Status == RoomStatus.Reserved),
                rooms.Count(r => r.Status == RoomStatus.Cleaning),
                rooms.Count(r => r.Status == RoomStatus.Maintenance)
            }
        };

        return View(vm);
    }
}
