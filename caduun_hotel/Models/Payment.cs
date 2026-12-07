using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace caduun_hotel.Models;

public class Payment
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Receipt #")]
    public string ReceiptNumber { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Reservation")]
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }

    [Required]
    [Column(TypeName = "numeric(18,2)")]
    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    [Required]
    [Display(Name = "Payment Method")]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    [Required]
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;

    [Display(Name = "Paid At")]
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;

    [StringLength(80)]
    [Display(Name = "Reference #")]
    public string? ReferenceNumber { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }

    public string? ProcessedByUserId { get; set; }
    public ApplicationUser? ProcessedByUser { get; set; }
}
