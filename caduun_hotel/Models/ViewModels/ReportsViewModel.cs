namespace caduun_hotel.Models.ViewModels;

public class ReportsViewModel
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string CurrencySymbol { get; set; } = "$";

    public decimal TotalRevenue { get; set; }
    public decimal TotalRefunds { get; set; }
    public decimal NetRevenue => TotalRevenue - TotalRefunds;
    public int TotalReservations { get; set; }
    public int CheckedInCount { get; set; }
    public int CheckedOutCount { get; set; }
    public int CancelledCount { get; set; }

    public int TotalRooms { get; set; }
    public decimal AverageDailyRate { get; set; }
    public decimal RevPar { get; set; }
    public double PeriodOccupancyRate { get; set; }

    public int HousekeepingCompleted { get; set; }
    public int HousekeepingPending { get; set; }

    public List<RevenueByMethodItem> RevenueByMethod { get; set; } = new();
    public List<RevenueByRoomTypeItem> RevenueByRoomType { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = new();
}

public class RevenueByMethodItem
{
    public PaymentMethod Method { get; set; }
    public int TransactionCount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class RevenueByRoomTypeItem
{
    public string RoomTypeName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public int TotalNights { get; set; }
    public decimal GrossAmount { get; set; }
}
