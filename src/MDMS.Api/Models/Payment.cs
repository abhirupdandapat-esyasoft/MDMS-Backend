
using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class Payment
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string PaymentOrderId { get; set; } =
        string.Empty;

    public string BillId { get; set; } =
        string.Empty;

    public string RazorpayPaymentId { get; set; } =
        string.Empty;

    public string? ReceiptNumber { get; set; }

    public decimal Amount { get; set; }

    public long AmountInPaise { get; set; }

    public string Currency { get; set; } = "INR";

    public PaymentMethod Method { get; set; } =
        PaymentMethod.Unknown;

    public PaymentStatus Status { get; set; } =
        PaymentStatus.Created;

    public bool IsTestMode { get; set; } = true;

    public bool SignatureVerified { get; set; }

    public bool SettlesBill { get; set; }

    public string? FailureCode { get; set; }

    public string? FailureReason { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? VerifiedAt { get; set; }

    public DateTime? CapturedAt { get; set; }

    public PaymentOrder PaymentOrder { get; set; } =
        null!;

    public Bill Bill { get; set; } = null!;
}
