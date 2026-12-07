using System.ComponentModel.DataAnnotations;

namespace caduun_hotel.Models;

public class Customer
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; }

    [Required]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(40)]
    [Display(Name = "ID Type")]
    public string? IdType { get; set; }

    [StringLength(60)]
    [Display(Name = "ID / Passport Number")]
    public string? IdNumber { get; set; }

    [StringLength(60)]
    public string? Nationality { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [Display(Name = "VIP Guest")]
    public bool VipStatus { get; set; }

    [StringLength(400)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
