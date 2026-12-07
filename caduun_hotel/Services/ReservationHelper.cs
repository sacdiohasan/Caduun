using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Services;

public static class ReservationHelper
{
    public static async Task<bool> HasOverlappingReservationAsync(
        ApplicationDbContext context,
        int roomId,
        DateOnly checkIn,
        DateOnly checkOut,
        int? excludeReservationId = null)
    {
        return await context.Reservations.AnyAsync(r =>
            r.RoomId == roomId &&
            r.Id != excludeReservationId &&
            r.Status != ReservationStatus.Cancelled &&
            r.Status != ReservationStatus.CheckedOut &&
            r.CheckInDate < checkOut &&
            r.CheckOutDate > checkIn);
    }

    public static string GenerateReservationCode()
    {
        var suffix = Random.Shared.Next(1000, 9999);
        return $"CAD-{DateTime.UtcNow:yyyyMMdd}-{suffix}";
    }

    public static string GenerateReceiptNumber()
    {
        var suffix = Random.Shared.Next(1000, 9999);
        return $"PAY-{DateTime.UtcNow:yyyyMMdd}-{suffix}";
    }
}
