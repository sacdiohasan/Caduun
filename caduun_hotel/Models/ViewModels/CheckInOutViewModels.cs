using System.ComponentModel.DataAnnotations;

namespace caduun_hotel.Models.ViewModels;

public class WalkInCheckInViewModel
{
    [Required]
    [Display(Name = "Guest")]
    public int CustomerId { get; set; }

    [Required]
    [Display(Name = "Available Room")]
    public int RoomId { get; set; }

    [Required]
    [Display(Name = "Check-Out Date")]
    public DateOnly CheckOutDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

    [Range(1, 20)]
    public int Adults { get; set; } = 1;

    [Range(0, 20)]
    public int Children { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Initial Payment")]
    public decimal InitialPayment { get; set; }

    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    [StringLength(500)]
    [Display(Name = "Special Requests")]
    public string? SpecialRequests { get; set; }
}

public class CheckOutActionViewModel
{
    public int ReservationId { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Additional Charges")]
    public decimal ExtraCharges { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Settlement Payment")]
    public decimal PaymentAmount { get; set; }

    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CreditCard;

    [StringLength(300)]
    public string? Notes { get; set; }
}
