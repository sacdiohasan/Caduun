using System.ComponentModel.DataAnnotations;

namespace caduun_hotel.Models;

public class Room
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Room Number")]
    public string RoomNumber { get; set; } = string.Empty;

    [Range(0, 100)]
    public int Floor { get; set; } = 1;

    [Required]
    [Display(Name = "Room Type")]
    public int RoomTypeId { get; set; }

    public RoomType? RoomType { get; set; }

    [Required]
    public RoomStatus Status { get; set; } = RoomStatus.Available;

    [StringLength(300)]
    public string? Notes { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<HousekeepingTask> HousekeepingTasks { get; set; } = new List<HousekeepingTask>();
}
