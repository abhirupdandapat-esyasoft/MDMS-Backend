namespace MDMS.Api.DTOs.Payments;

public sealed record PaymentHistoryItem(
    string Id,
    string BillId,
    string BillNumber,
    string MeterId,
    string RazorpayPaymentId,
    string? RazorpayOrderId,
    string? ReceiptNumber,
    decimal Amount,
    string Currency,
    string Method,
    string Status,
    bool IsTestMode,
    bool SignatureVerified,
    bool SettlesBill,
    bool ReceiptAvailable,
    DateTime CreatedAt,
    DateTime? VerifiedAt,
    DateTime? CapturedAt
);

public sealed record PaymentHistoryResponse(
    IReadOnlyList<PaymentHistoryItem> Data,
    int Items,
    int Page,
    int PageSize,
    int Pages
);

public sealed record PaymentReceiptData(
    string PaymentId,
    string ReceiptNumber,
    string BillNumber,
    string MeterId,
    string CustomerName,
    string RazorpayPaymentId,
    string RazorpayOrderId,
    decimal Amount,
    string Currency,
    string Method,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateTime VerifiedAt,
    bool IsTestMode
);

public sealed record ReceiptVerificationResponse(
    bool Valid,
    string ReceiptNumber,
    decimal Amount,
    string Currency,
    string Status,
    bool IsTestMode,
    DateTime? VerifiedAt
);