using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace caduun_hotel.Models;

public class HotelSetting
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Hotel Name")]
    public string HotelName { get; set; } = "Caduun Hotel";

    [StringLength(200)]
    public string? Tagline { get; set; } = "Modern Hospitality & Comfort";

    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; } = "info@caduunhotel.com";

    [StringLength(40)]
    public string? Phone { get; set; } = "+1 (555) 234-5678";

    [StringLength(250)]
    public string? Address { get; set; } = "100 Marina Boulevard, Waterfront District";

    [Required]
    [StringLength(10)]
    [Display(Name = "Currency Symbol")]
    public string CurrencySymbol { get; set; } = "$";

    [Required]
    [StringLength(10)]
    [Display(Name = "Currency Code")]
    public string CurrencyCode { get; set; } = "USD";

    [Column(TypeName = "numeric(5,2)")]
    [Range(0, 50)]
    [Display(Name = "Default Tax Rate (%)")]
    public decimal DefaultTaxRate { get; set; } = 10.00m;

    [Required]
    [StringLength(10)]
    [Display(Name = "Default Check-In Time")]
    public string DefaultCheckInTime { get; set; } = "14:00";

    [Required]
    [StringLength(10)]
    [Display(Name = "Default Check-Out Time")]
    public string DefaultCheckOutTime { get; set; } = "11:00";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
