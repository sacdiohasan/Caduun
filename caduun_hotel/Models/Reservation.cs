using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace caduun_hotel.Models;

public class Reservation
{
    public int Id { get; set; }

    [Required]
    [StringLength(24)]
    [Display(Name = "Reservation Code")]
    public string ReservationCode { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Customer / Guest")]
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    [Required]
    [Display(Name = "Room")]
    public int RoomId { get; set; }
    public Room? Room { get; set; }

    [Required]
    [Display(Name = "Check-In Date")]
    public DateOnly CheckInDate { get; set; }

    [Required]
    [Display(Name = "Check-Out Date")]
    public DateOnly CheckOutDate { get; set; }

    [Display(Name = "Actual Check-In")]
    public DateTime? ActualCheckInAt { get; set; }

    [Display(Name = "Actual Check-Out")]
    public DateTime? ActualCheckOutAt { get; set; }

    [Range(1, 20)]
    public int Adults { get; set; } = 1;

    [Range(0, 20)]
    public int Children { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    [Display(Name = "Nightly Rate")]
    public decimal NightlyRate { get; set; }

    [Column(TypeName = "numeric(5,2)")]
    [Display(Name = "Tax Rate (%)")]
    public decimal TaxRate { get; set; } = 10.00m;

    [Column(TypeName = "numeric(18,2)")]
    [Range(0, 100000)]
    [Display(Name = "Discount")]
    public decimal DiscountAmount { get; set; }

    [Column(TypeName = "numeric(18,2)")]
    [Range(0, 100000)]
    [Display(Name = "Extra Charges")]
    public decimal ExtraCharges { get; set; }

    [Required]
    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;

    [StringLength(500)]
    [Display(Name = "Special Requests")]
    public string? SpecialRequests { get; set; }

    public string? CreatedByUserId { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [NotMapped]
    public int Nights => Math.Max(1, CheckOutDate.DayNumber - CheckInDate.DayNumber);

    [NotMapped]
    public decimal RoomSubtotal => Nights * NightlyRate;

    [NotMapped]
    public decimal TaxableSubtotal => Math.Max(0m, RoomSubtotal - DiscountAmount + ExtraCharges);

    [NotMapped]
    public decimal TaxAmount => Math.Round(TaxableSubtotal * (TaxRate / 100m), 2);

    [NotMapped]
    public decimal TotalAmount => Math.Round(TaxableSubtotal + TaxAmount, 2);

    [NotMapped]
    public decimal PaidAmount => Payments
        .Where(p => p.Status == PaymentStatus.Completed)
        .Sum(p => p.Amount);

    [NotMapped]
    public decimal BalanceDue => Math.Max(0m, TotalAmount - PaidAmount);
}
