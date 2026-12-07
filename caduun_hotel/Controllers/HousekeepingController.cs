using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class HousekeepingController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HousekeepingController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(HousekeepingStatus? status, TaskPriority? priority)
    {
        var query = _context.HousekeepingTasks
            .Include(t => t.Room).ThenInclude(r => r!.RoomType)
            .Include(t => t.AssignedToUser)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        ViewBag.Status = status;
        ViewBag.Priority = priority;
        ViewBag.RoomsInCleaning = await _context.Rooms.CountAsync(r => r.Status == RoomStatus.Cleaning);

        var tasks = await query
            .OrderBy(t => t.Status)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.ScheduledDate)
            .ToListAsync();

        return View(tasks);
    }

    public async Task<IActionResult> Create(int? roomId)
    {
        await PopulateLookupsAsync(roomId);
        return View(new HousekeepingTask
        {
            RoomId = roomId ?? 0,
            ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HousekeepingTask task)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(task.RoomId, task.AssignedToUserId);
            return View(task);
        }

        task.CreatedAt = DateTime.UtcNow;
        if (task.TaskType is HousekeepingTaskType.StandardCleaning or HousekeepingTaskType.DeepClean or HousekeepingTaskType.TurnoverAfterCheckout)
        {
            var room = await _context.Rooms.FindAsync(task.RoomId);
            if (room != null && room.Status == RoomStatus.Available)
            {
                room.Status = RoomStatus.Cleaning;
            }
        }

        _context.HousekeepingTasks.Add(task);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Housekeeping task created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, HousekeepingStatus status)
    {
        var task = await _context.HousekeepingTasks
            .Include(t => t.Room)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null) return NotFound();

        task.Status = status;
        if (status is HousekeepingStatus.Completed or HousekeepingStatus.Verified)
        {
            task.CompletedAt ??= DateTime.UtcNow;
            if (task.Room != null && task.Room.Status == RoomStatus.Cleaning)
            {
                task.Room.Status = RoomStatus.Available;
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Task for Room {task.Room?.RoomNumber} marked as {status}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await _context.HousekeepingTasks.FindAsync(id);
        if (task == null) return NotFound();

        _context.HousekeepingTasks.Remove(task);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Housekeeping task removed.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(int? roomId = null, string? userId = null)
    {
        var rooms = await _context.Rooms
            .Where(r => r.IsActive)
            .OrderBy(r => r.RoomNumber)
            .Select(r => new { r.Id, Label = $"Room {r.RoomNumber} ({r.Status})" })
            .ToListAsync();

        var staff = await _userManager.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, Label = $"{u.FullName} ({u.JobTitle ?? "Staff"})" })
            .ToListAsync();

        ViewBag.Rooms = new SelectList(rooms, "Id", "Label", roomId);
        ViewBag.Staff = new SelectList(staff, "Id", "Label", userId);
    }
}
