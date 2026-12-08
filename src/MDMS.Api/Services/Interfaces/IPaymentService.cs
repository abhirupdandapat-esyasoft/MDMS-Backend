using MDMS.Api.DTOs.Payments;

namespace MDMS.Api.Services.Interfaces;

public interface IPaymentService
{
    Task<PaymentOrderResponse> CreateOrderAsync(
        CreatePaymentOrderRequest request,
        CancellationToken ct = default);

    Task<PaymentOrderStatusResponse?> GetOrderAsync(
        string orderId,
        CancellationToken ct = default);
}