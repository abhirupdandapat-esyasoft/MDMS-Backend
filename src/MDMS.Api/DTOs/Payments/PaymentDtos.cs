using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Payments;

public sealed class CreatePaymentOrderRequest
{
    [Required]
    public string BillId { get; set; }
        = string.Empty;
}

public sealed record PaymentOrderResponse(
    string Id,
    string BillId,
    string RazorpayOrderId,
    string KeyId,
    long AmountInPaise,
    decimal Amount,
    string Currency,
    string Status,
    bool Reused
);

public sealed record PaymentOrderStatusResponse(
    string Id,
    string BillId,
    string RazorpayOrderId,
    decimal Amount,
    string Currency,
    string Status,
    DateTime CreatedAt
);

public sealed record RazorpayOrderResult(
    string Id,
    long Amount,
    string Currency,
    string Receipt,
    string Status,
    long AmountPaid,
    long AmountDue
);

public sealed class VerifyPaymentRequest
{
    [Required]
    [MaxLength(64)]
    public string PaymentOrderId { get; set; } = "";

    [Required]
    [MaxLength(100)]
    public string RazorpayOrderId { get; set; } = "";

    [Required]
    [MaxLength(100)]
    public string RazorpayPaymentId { get; set; } = "";

    [Required]
    [StringLength(64, MinimumLength = 64)]
    public string RazorpaySignature { get; set; } = "";
}

public sealed record RazorpayPaymentResult(
    string Id,
    string OrderId,
    long Amount,
    string Currency,
    string Status,
    bool Captured,
    string Method,
    long AmountRefunded
);

public sealed record PaymentVerificationResponse(
    string PaymentId,
    string PaymentOrderId,
    string BillId,
    string RazorpayPaymentId,
    decimal Amount,
    string Status,
    bool BillPaid,
    bool AlreadyProcessed
);