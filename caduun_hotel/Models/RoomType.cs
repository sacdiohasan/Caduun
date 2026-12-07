using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace caduun_hotel.Models;

public class RoomType
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    [Display(Name = "Room Type Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    [Column(TypeName = "numeric(18,2)")]
    [Range(1, 100000)]
    [Display(Name = "Base Rate / Night")]
    public decimal BaseRatePerNight { get; set; }

    [Required]
    [Range(1, 20)]
    [Display(Name = "Max Occupancy")]
    public int MaxOccupancy { get; set; } = 2;

    [StringLength(300)]
    public string? Amenities { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}
