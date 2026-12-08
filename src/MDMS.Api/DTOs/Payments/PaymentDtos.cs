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