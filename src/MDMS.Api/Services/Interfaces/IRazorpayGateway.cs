using MDMS.Api.DTOs.Payments;

namespace MDMS.Api.Services.Interfaces;

public interface IRazorpayGateway
{
    Task<RazorpayOrderResult> CreateOrderAsync(
        long amountInPaise,
        string receipt,
        CancellationToken ct = default);

    Task<RazorpayOrderResult> GetOrderAsync(
        string razorpayOrderId,
        CancellationToken ct = default);

    Task<RazorpayPaymentResult> GetPaymentAsync(
        string razorpayPaymentId,
        CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetOrderPaymentIdsAsync(
        string razorpayOrderId,
        CancellationToken ct = default);
}