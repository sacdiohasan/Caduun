using caduun_hotel.Models;

namespace caduun_hotel.Services;

public static class BadgeHelper
{
    public static string RoomStatusClass(RoomStatus status) => status switch
    {
        RoomStatus.Available => "bg-success-subtle text-success border border-success-subtle",
        RoomStatus.Occupied => "bg-primary-subtle text-primary border border-primary-subtle",
        RoomStatus.Reserved => "bg-info-subtle text-info border border-info-subtle",
        RoomStatus.Cleaning => "bg-warning-subtle text-warning border border-warning-subtle",
        RoomStatus.Maintenance => "bg-danger-subtle text-danger border border-danger-subtle",
        _ => "bg-secondary"
    };

    public static string ReservationStatusClass(ReservationStatus status) => status switch
    {
        ReservationStatus.Confirmed => "bg-info-subtle text-info border border-info-subtle",
        ReservationStatus.Pending => "bg-warning-subtle text-warning border border-warning-subtle",
        ReservationStatus.CheckedIn => "bg-primary-subtle text-primary border border-primary-subtle",
        ReservationStatus.CheckedOut => "bg-success-subtle text-success border border-success-subtle",
        ReservationStatus.Cancelled => "bg-danger-subtle text-danger border border-danger-subtle",
        _ => "bg-secondary"
    };

    public static string PaymentStatusClass(PaymentStatus status) => status switch
    {
        PaymentStatus.Completed => "bg-success-subtle text-success border border-success-subtle",
        PaymentStatus.Pending => "bg-warning-subtle text-warning border border-warning-subtle",
        PaymentStatus.Refunded => "bg-danger-subtle text-danger border border-danger-subtle",
        _ => "bg-secondary"
    };

    public static string HousekeepingStatusClass(HousekeepingStatus status) => status switch
    {
        HousekeepingStatus.Pending => "bg-warning-subtle text-warning border border-warning-subtle",
        HousekeepingStatus.InProgress => "bg-info-subtle text-info border border-info-subtle",
        HousekeepingStatus.Completed => "bg-primary-subtle text-primary border border-primary-subtle",
        HousekeepingStatus.Verified => "bg-success-subtle text-success border border-success-subtle",
        _ => "bg-secondary"
    };

    public static string PriorityClass(TaskPriority priority) => priority switch
    {
        TaskPriority.Urgent => "bg-danger text-white",
        TaskPriority.High => "bg-warning text-dark",
        TaskPriority.Normal => "bg-info-subtle text-info",
        TaskPriority.Low => "bg-secondary-subtle text-secondary",
        _ => "bg-secondary"
    };
}
