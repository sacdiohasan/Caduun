namespace caduun_hotel.Models;

public enum RoomStatus
{
    Available = 0,
    Occupied = 1,
    Reserved = 2,
    Cleaning = 3,
    Maintenance = 4
}

public enum ReservationStatus
{
    Pending = 0,
    Confirmed = 1,
    CheckedIn = 2,
    CheckedOut = 3,
    Cancelled = 4
}

public enum PaymentMethod
{
    Cash = 0,
    CreditCard = 1,
    DebitCard = 2,
    BankTransfer = 3,
    MobileMoney = 4
}

public enum PaymentStatus
{
    Completed = 0,
    Pending = 1,
    Refunded = 2
}

public enum HousekeepingTaskType
{
    StandardCleaning = 0,
    DeepClean = 1,
    TurnoverAfterCheckout = 2,
    Inspection = 3,
    MaintenancePrep = 4
}

public enum TaskPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}

public enum HousekeepingStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Verified = 3
}
