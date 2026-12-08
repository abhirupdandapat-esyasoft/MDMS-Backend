using MDMS.Api.DTOs.Payments;

namespace MDMS.Api.Services.Interfaces;

public interface IPaymentHistoryService
{
    Task<PaymentHistoryResponse> GetHistoryAsync(
        int page,
        int pageSize,
        string? status,
        string? method,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct = default);

    Task<PaymentHistoryItem?> GetByIdAsync(
        string paymentId,
        CancellationToken ct = default);

    Task<PaymentReceiptData?> GetReceiptAsync(
        string paymentId,
        CancellationToken ct = default);

    Task<PaymentReceiptData?> GetBillReceiptAsync(
        string billId,
        CancellationToken ct = default);

    Task<ReceiptVerificationResponse?> VerifyReceiptAsync(
        string receiptNumber,
        CancellationToken ct = default);
}