using System.ComponentModel.DataAnnotations;

namespace caduun_hotel.Models;

public class HousekeepingTask
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Room")]
    public int RoomId { get; set; }
    public Room? Room { get; set; }

    [Required]
    [Display(Name = "Task Type")]
    public HousekeepingTaskType TaskType { get; set; } = HousekeepingTaskType.StandardCleaning;

    [Required]
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    [Required]
    public HousekeepingStatus Status { get; set; } = HousekeepingStatus.Pending;

    [Display(Name = "Assigned Staff")]
    public string? AssignedToUserId { get; set; }
    public ApplicationUser? AssignedToUser { get; set; }

    [Required]
    [Display(Name = "Scheduled Date")]
    public DateOnly ScheduledDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [StringLength(400)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Completed At")]
    public DateTime? CompletedAt { get; set; }
}
