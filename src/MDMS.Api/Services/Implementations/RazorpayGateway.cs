
using System.Net.Http.Json;
using System.Text.Json;

using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.Services.Implementations;

public sealed class RazorpayGateway
    : IRazorpayGateway
{
    private readonly IHttpClientFactory _factory;

    private readonly ILogger<RazorpayGateway> _logger;

    public RazorpayGateway(
        IHttpClientFactory factory,
        ILogger<RazorpayGateway> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<RazorpayOrderResult>
        CreateOrderAsync(
            long amountInPaise,
            string receipt,
            CancellationToken ct = default)
    {
        if (amountInPaise < 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amountInPaise));
        }

        if (string.IsNullOrWhiteSpace(receipt)
            || receipt.Length > 40)
        {
            throw new ArgumentException(
                "Invalid order receipt.",
                nameof(receipt));
        }

        var client = _factory.CreateClient(
            "Razorpay");

        var request = new
        {
            amount = amountInPaise,
            currency = "INR",
            receipt,
            partial_payment = false
        };

        using var response = await SendAsync(
            () => client.PostAsJsonAsync(
                "orders",
                request,
                ct),
            ct);

        var result = await ReadOrderAsync(
            response,
            ct);

        if (result.Amount != amountInPaise
            || result.Currency != "INR"
            || result.Receipt != receipt
            || result.Status != "created"
            || result.AmountPaid != 0
            || result.AmountDue != amountInPaise)
        {
            throw new PaymentGatewayException(
                "Razorpay returned unexpected order details.");
        }

        return result;
    }

    public async Task<RazorpayOrderResult>
        GetOrderAsync(
            string razorpayOrderId,
            CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(
                razorpayOrderId)
            || !razorpayOrderId.StartsWith(
                "order_",
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Invalid Razorpay order ID.");
        }

        var client = _factory.CreateClient(
            "Razorpay");

        using var response = await SendAsync(
            () => client.GetAsync(
                $"orders/{Uri.EscapeDataString(razorpayOrderId)}",
                ct),
            ct);

        var result = await ReadOrderAsync(
            response,
            ct);

        if (result.Id != razorpayOrderId)
        {
            throw new PaymentGatewayException(
                "Razorpay order identity mismatch.");
        }

        return result;
    }

    private async Task<HttpResponseMessage>
        SendAsync(
            Func<Task<HttpResponseMessage>> send,
            CancellationToken ct)
    {
        try
        {
            return await send();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                "Razorpay network request failed.");

            throw new PaymentGatewayException(
                "Payment gateway is unavailable.",
                ex);
        }
        catch (OperationCanceledException ex)
            when (!ct.IsCancellationRequested)
        {
            throw new PaymentGatewayException(
                "Payment gateway request timed out.",
                ex);
        }
    }

    private async Task<RazorpayOrderResult>
        ReadOrderAsync(
            HttpResponseMessage response,
            CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Razorpay returned HTTP {StatusCode}",
                (int)response.StatusCode);

            throw new PaymentGatewayException(
                "Payment gateway rejected the request.");
        }

        try
        {
            await using var stream =
                await response.Content
                    .ReadAsStreamAsync(ct);

            using var document =
                await JsonDocument.ParseAsync(
                    stream,
                    cancellationToken: ct);

            var root = document.RootElement;

            var result = new RazorpayOrderResult(
                root.GetProperty("id")
                    .GetString() ?? "",

                root.GetProperty("amount")
                    .GetInt64(),

                root.GetProperty("currency")
                    .GetString() ?? "",

                root.GetProperty("receipt")
                    .GetString() ?? "",

                root.GetProperty("status")
                    .GetString() ?? "",

                root.GetProperty("amount_paid")
                    .GetInt64(),

                root.GetProperty("amount_due")
                    .GetInt64()
            );

            if (!result.Id.StartsWith(
                "order_",
                StringComparison.Ordinal))
            {
                throw new PaymentGatewayException(
                    "Invalid Razorpay order response.");
            }

            return result;
        }
        catch (Exception ex)
            when (ex is JsonException
                or KeyNotFoundException
                or InvalidOperationException
                or FormatException)
        {
            throw new PaymentGatewayException(
                "Invalid payment gateway response.",
                ex);
        }
    }
}
