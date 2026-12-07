namespace caduun_hotel.Models.ViewModels;

public class DashboardViewModel
{
    public string HotelName { get; set; } = "Caduun Hotel";
    public string CurrencySymbol { get; set; } = "$";

    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int ReservedRooms { get; set; }
    public int CleaningRooms { get; set; }
    public int MaintenanceRooms { get; set; }

    public double OccupancyRate => TotalRooms > 0
        ? Math.Round((double)OccupiedRooms / TotalRooms * 100, 1)
        : 0;

    public int TodayCheckInsCount { get; set; }
    public int TodayCheckOutsCount { get; set; }
    public int ActiveReservationsCount { get; set; }
    public int TotalCustomersCount { get; set; }
    public int PendingHousekeepingCount { get; set; }

    public decimal TodayRevenue { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public decimal OutstandingBalance { get; set; }

    public List<Room> Rooms { get; set; } = new();
    public List<Reservation> TodayArrivals { get; set; } = new();
    public List<Reservation> TodayDepartures { get; set; } = new();
    public List<Payment> RecentPayments { get; set; } = new();
    public List<HousekeepingTask> PriorityTasks { get; set; } = new();

    public List<string> RevenueChartLabels { get; set; } = new();
    public List<decimal> RevenueChartValues { get; set; } = new();
    public List<string> RoomStatusLabels { get; set; } = new();
    public List<int> RoomStatusCounts { get; set; } = new();
}
