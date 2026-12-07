using caduun_hotel.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Data;

public static class DbInitializer
{
    public static readonly string[] Roles = { "Admin", "Manager", "Receptionist", "Housekeeper" };

    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        try
        {
            await context.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database migration failed during startup. Verify Supabase PostgreSQL connection settings.");
            throw;
        }

        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var admin = await EnsureUserAsync(
            userManager,
            "admin@caduunhotel.com",
            "System Administrator",
            "General Manager",
            "Admin@12345",
            "Admin");

        await EnsureUserAsync(
            userManager,
            "manager@caduunhotel.com",
            "Amina Hassan",
            "Operations Manager",
            "Manager@12345",
            "Manager");

        var receptionist = await EnsureUserAsync(
            userManager,
            "reception@caduunhotel.com",
            "Omar Farah",
            "Front Desk Officer",
            "Staff@12345",
            "Receptionist");

        var housekeeper = await EnsureUserAsync(
            userManager,
            "housekeeping@caduunhotel.com",
            "Halima Ali",
            "Lead Housekeeper",
            "Staff@12345",
            "Housekeeper");

        if (!await context.HotelSettings.AnyAsync())
        {
            context.HotelSettings.Add(new HotelSetting
            {
                HotelName = "Caduun Hotel",
                Tagline = "Modern Hospitality & Comfort",
                Email = "info@caduunhotel.com",
                Phone = "+252 61 500 0100",
                Address = "100 Marina Boulevard, Waterfront District",
                CurrencySymbol = "$",
                CurrencyCode = "USD",
                DefaultTaxRate = 10.00m,
                DefaultCheckInTime = "14:00",
                DefaultCheckOutTime = "11:00",
                UpdatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        if (!await context.RoomTypes.AnyAsync())
        {
            var roomTypes = new List<RoomType>
            {
                new()
                {
                    Name = "Standard Single",
                    Description = "Cozy room designed for solo travelers with workspace and city view.",
                    BaseRatePerNight = 85.00m,
                    MaxOccupancy = 1,
                    Amenities = "Free Wi-Fi, Smart TV, Air Conditioning, Work Desk",
                    IsActive = true
                },
                new()
                {
                    Name = "Deluxe Queen",
                    Description = "Spacious queen room featuring modern decor, rain shower, and lounge chair.",
                    BaseRatePerNight = 135.00m,
                    MaxOccupancy = 2,
                    Amenities = "Free Wi-Fi, 55\" Smart TV, Mini Bar, Coffee Maker, Balcony",
                    IsActive = true
                },
                new()
                {
                    Name = "Executive Suite",
                    Description = "Separate living area and bedroom with panoramic oceanfront views.",
                    BaseRatePerNight = 220.00m,
                    MaxOccupancy = 4,
                    Amenities = "Free Wi-Fi, Living Lounge, Mini Bar, Bathtub, Breakfast Included",
                    IsActive = true
                },
                new()
                {
                    Name = "Presidential Suite",
                    Description = "Top-floor luxury suite with private dining, terrace, and VIP concierge.",
                    BaseRatePerNight = 390.00m,
                    MaxOccupancy = 6,
                    Amenities = "VIP Lounge, Jacuzzi, Kitchenette, Private Terrace, Airport Transfer",
                    IsActive = true
                }
            };
            context.RoomTypes.AddRange(roomTypes);
            await context.SaveChangesAsync();
        }

        if (!await context.Rooms.AnyAsync())
        {
            var types = await context.RoomTypes.OrderBy(t => t.BaseRatePerNight).ToListAsync();
            var standard = types[0];
            var deluxe = types[1];
            var executive = types[2];
            var presidential = types[3];

            var rooms = new List<Room>
            {
                new() { RoomNumber = "101", Floor = 1, RoomTypeId = standard.Id, Status = RoomStatus.Available },
                new() { RoomNumber = "102", Floor = 1, RoomTypeId = standard.Id, Status = RoomStatus.Occupied },
                new() { RoomNumber = "103", Floor = 1, RoomTypeId = standard.Id, Status = RoomStatus.Cleaning, Notes = "Awaiting turnover" },
                new() { RoomNumber = "104", Floor = 1, RoomTypeId = deluxe.Id, Status = RoomStatus.Available },
                new() { RoomNumber = "201", Floor = 2, RoomTypeId = deluxe.Id, Status = RoomStatus.Occupied },
                new() { RoomNumber = "202", Floor = 2, RoomTypeId = deluxe.Id, Status = RoomStatus.Reserved },
                new() { RoomNumber = "203", Floor = 2, RoomTypeId = deluxe.Id, Status = RoomStatus.Available },
                new() { RoomNumber = "204", Floor = 2, RoomTypeId = executive.Id, Status = RoomStatus.Available },
                new() { RoomNumber = "301", Floor = 3, RoomTypeId = executive.Id, Status = RoomStatus.Occupied },
                new() { RoomNumber = "302", Floor = 3, RoomTypeId = executive.Id, Status = RoomStatus.Maintenance, Notes = "AC filter service" },
                new() { RoomNumber = "303", Floor = 3, RoomTypeId = presidential.Id, Status = RoomStatus.Available },
                new() { RoomNumber = "304", Floor = 3, RoomTypeId = presidential.Id, Status = RoomStatus.Reserved }
            };
            context.Rooms.AddRange(rooms);
            await context.SaveChangesAsync();
        }

        if (!await context.Customers.AnyAsync())
        {
            var customers = new List<Customer>
            {
                new() { FullName = "Abdiqani Warsame", Email = "abdiqani@example.com", Phone = "+252615112233", IdType = "Passport", IdNumber = "P901234", Nationality = "Somali", VipStatus = true },
                new() { FullName = "Sarah Jenkins", Email = "sarah.j@example.com", Phone = "+14155550192", IdType = "Passport", IdNumber = "US882190", Nationality = "American", VipStatus = false },
                new() { FullName = "Mohamed Nur", Email = "mnur@example.com", Phone = "+254712345678", IdType = "National ID", IdNumber = "KE445210", Nationality = "Kenyan", VipStatus = true },
                new() { FullName = "Elena Rostova", Email = "elena.r@example.com", Phone = "+447700900123", IdType = "Passport", IdNumber = "UK552311", Nationality = "British", VipStatus = false },
                new() { FullName = "Yusuf Ibrahim", Email = "yusuf.i@example.com", Phone = "+252615998877", IdType = "Driver License", IdNumber = "DL7721", Nationality = "Somali", VipStatus = false }
            };
            context.Customers.AddRange(customers);
            await context.SaveChangesAsync();
        }

        if (!await context.Reservations.AnyAsync())
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var customers = await context.Customers.OrderBy(c => c.Id).ToListAsync();
            var rooms = await context.Rooms.Include(r => r.RoomType).OrderBy(r => r.RoomNumber).ToListAsync();

            var room102 = rooms.First(r => r.RoomNumber == "102");
            var room201 = rooms.First(r => r.RoomNumber == "201");
            var room202 = rooms.First(r => r.RoomNumber == "202");
            var room301 = rooms.First(r => r.RoomNumber == "301");
            var room304 = rooms.First(r => r.RoomNumber == "304");
            var room101 = rooms.First(r => r.RoomNumber == "101");

            var reservations = new List<Reservation>
            {
                new()
                {
                    ReservationCode = $"CAD-{today:yyyyMMdd}-001",
                    CustomerId = customers[0].Id,
                    RoomId = room301.Id,
                    CheckInDate = today.AddDays(-2),
                    CheckOutDate = today.AddDays(2),
                    ActualCheckInAt = DateTime.UtcNow.AddDays(-2),
                    Adults = 2,
                    NightlyRate = room301.RoomType!.BaseRatePerNight,
                    TaxRate = 10.00m,
                    Status = ReservationStatus.CheckedIn,
                    SpecialRequests = "High floor, extra pillows",
                    CreatedByUserId = receptionist?.Id ?? admin.Id
                },
                new()
                {
                    ReservationCode = $"CAD-{today:yyyyMMdd}-002",
                    CustomerId = customers[1].Id,
                    RoomId = room201.Id,
                    CheckInDate = today.AddDays(-1),
                    CheckOutDate = today,
                    ActualCheckInAt = DateTime.UtcNow.AddDays(-1),
                    Adults = 2,
                    NightlyRate = room201.RoomType!.BaseRatePerNight,
                    TaxRate = 10.00m,
                    Status = ReservationStatus.CheckedIn,
                    CreatedByUserId = receptionist?.Id ?? admin.Id
                },
                new()
                {
                    ReservationCode = $"CAD-{today:yyyyMMdd}-003",
                    CustomerId = customers[2].Id,
                    RoomId = room102.Id,
                    CheckInDate = today.AddDays(-1),
                    CheckOutDate = today.AddDays(3),
                    ActualCheckInAt = DateTime.UtcNow.AddDays(-1),
                    Adults = 1,
                    NightlyRate = room102.RoomType!.BaseRatePerNight,
                    TaxRate = 10.00m,
                    Status = ReservationStatus.CheckedIn,
                    CreatedByUserId = receptionist?.Id ?? admin.Id
                },
                new()
                {
                    ReservationCode = $"CAD-{today:yyyyMMdd}-004",
                    CustomerId = customers[3].Id,
                    RoomId = room202.Id,
                    CheckInDate = today,
                    CheckOutDate = today.AddDays(3),
                    Adults = 2,
                    NightlyRate = room202.RoomType!.BaseRatePerNight,
                    TaxRate = 10.00m,
                    Status = ReservationStatus.Confirmed,
                    SpecialRequests = "Airport pickup requested",
                    CreatedByUserId = receptionist?.Id ?? admin.Id
                },
                new()
                {
                    ReservationCode = $"CAD-{today:yyyyMMdd}-005",
                    CustomerId = customers[4].Id,
                    RoomId = room304.Id,
                    CheckInDate = today.AddDays(1),
                    CheckOutDate = today.AddDays(4),
                    Adults = 3,
                    Children = 1,
                    NightlyRate = room304.RoomType!.BaseRatePerNight,
                    TaxRate = 10.00m,
                    Status = ReservationStatus.Confirmed,
                    CreatedByUserId = admin.Id
                },
                new()
                {
                    ReservationCode = $"CAD-{today.AddDays(-4):yyyyMMdd}-006",
                    CustomerId = customers[0].Id,
                    RoomId = room101.Id,
                    CheckInDate = today.AddDays(-4),
                    CheckOutDate = today.AddDays(-2),
                    ActualCheckInAt = DateTime.UtcNow.AddDays(-4),
                    ActualCheckOutAt = DateTime.UtcNow.AddDays(-2),
                    Adults = 1,
                    NightlyRate = room101.RoomType!.BaseRatePerNight,
                    TaxRate = 10.00m,
                    Status = ReservationStatus.CheckedOut,
                    CreatedByUserId = receptionist?.Id ?? admin.Id
                }
            };

            context.Reservations.AddRange(reservations);
            await context.SaveChangesAsync();

            var payments = new List<Payment>
            {
                new()
                {
                    ReceiptNumber = $"PAY-{today:yyyyMMdd}-001",
                    ReservationId = reservations[0].Id,
                    Amount = 500.00m,
                    Method = PaymentMethod.CreditCard,
                    Status = PaymentStatus.Completed,
                    PaidAt = DateTime.UtcNow.AddDays(-2),
                    ReferenceNumber = "TXN-88412",
                    ProcessedByUserId = receptionist?.Id ?? admin.Id
                },
                new()
                {
                    ReceiptNumber = $"PAY-{today:yyyyMMdd}-002",
                    ReservationId = reservations[1].Id,
                    Amount = 148.50m,
                    Method = PaymentMethod.MobileMoney,
                    Status = PaymentStatus.Completed,
                    PaidAt = DateTime.UtcNow.AddDays(-1),
                    ReferenceNumber = "MM-44219",
                    ProcessedByUserId = receptionist?.Id ?? admin.Id
                },
                new()
                {
                    ReceiptNumber = $"PAY-{today.AddDays(-2):yyyyMMdd}-003",
                    ReservationId = reservations[5].Id,
                    Amount = 187.00m,
                    Method = PaymentMethod.Cash,
                    Status = PaymentStatus.Completed,
                    PaidAt = DateTime.UtcNow.AddDays(-2),
                    ProcessedByUserId = receptionist?.Id ?? admin.Id
                }
            };
            context.Payments.AddRange(payments);
            await context.SaveChangesAsync();
        }

        if (!await context.HousekeepingTasks.AnyAsync())
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var room103 = await context.Rooms.FirstAsync(r => r.RoomNumber == "103");
            var room202 = await context.Rooms.FirstAsync(r => r.RoomNumber == "202");
            var room302 = await context.Rooms.FirstAsync(r => r.RoomNumber == "302");

            context.HousekeepingTasks.AddRange(
                new HousekeepingTask
                {
                    RoomId = room103.Id,
                    TaskType = HousekeepingTaskType.TurnoverAfterCheckout,
                    Priority = TaskPriority.High,
                    Status = HousekeepingStatus.InProgress,
                    AssignedToUserId = housekeeper?.Id,
                    ScheduledDate = today,
                    Notes = "Sanitize bathroom and refresh linens"
                },
                new HousekeepingTask
                {
                    RoomId = room202.Id,
                    TaskType = HousekeepingTaskType.Inspection,
                    Priority = TaskPriority.Urgent,
                    Status = HousekeepingStatus.Pending,
                    AssignedToUserId = housekeeper?.Id,
                    ScheduledDate = today,
                    Notes = "Pre-arrival VIP check for today's check-in"
                },
                new HousekeepingTask
                {
                    RoomId = room302.Id,
                    TaskType = HousekeepingTaskType.MaintenancePrep,
                    Priority = TaskPriority.Normal,
                    Status = HousekeepingStatus.Pending,
                    ScheduledDate = today,
                    Notes = "Prepare suite for HVAC technician"
                }
            );
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string jobTitle,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                JobTitle = jobTitle,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
