
using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class PaymentOrder
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string BillId { get; set; } =
        string.Empty;

    public string RequestedById { get; set; } =
        string.Empty;

    public string? RazorpayOrderId { get; set; }

    public string Receipt { get; set; } =
        string.Empty;

    public string IdempotencyKey { get; set; } =
        string.Empty;

    public decimal Amount { get; set; }

    public long AmountInPaise { get; set; }

    public string Currency { get; set; } = "INR";

    public PaymentOrderStatus Status { get; set; } =
        PaymentOrderStatus.Creating;

    public bool IsTestMode { get; set; } = true;

    public string? FailureReason { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    public Bill Bill { get; set; } = null!;

    public User RequestedBy { get; set; } = null!;

    public ICollection<Payment> Payments { get; set; }
        = new List<Payment>();
}
