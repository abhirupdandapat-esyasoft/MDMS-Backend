
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Exports;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.CustomerOnly)]
[Route("api/payments")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class PaymentHistoryController
    : ControllerBase
{
    private readonly IPaymentHistoryService _service;

    private readonly IConfiguration _configuration;

    public PaymentHistoryController(
        IPaymentHistoryService service,
        IConfiguration configuration)
    {
        _service = service;
        _configuration = configuration;
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        [FromQuery] string? method = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _service.GetHistoryAsync(
                page,
                pageSize,
                status,
                method,
                from,
                to,
                ct);

            return Ok(result);
        }
        catch (PaymentOperationException ex)
        {
            return Problem(
                statusCode: ex.StatusCode,
                title: "Unable to retrieve payments",
                detail: ex.Message);
        }
    }

    [HttpGet("history/{paymentId}")]
    public async Task<IActionResult> GetPayment(
        string paymentId,
        CancellationToken ct)
    {
        var payment = await _service.GetByIdAsync(
            paymentId, ct);

        return payment is null
            ? NotFound()
            : Ok(payment);
    }

    [HttpGet("history/{paymentId}/receipt")]
    public async Task<IActionResult> DownloadReceipt(
        string paymentId,
        CancellationToken ct)
    {
        var receipt = await _service.GetReceiptAsync(
            paymentId, ct);

        return receipt is null
            ? NotFound()
            : GenerateReceipt(receipt);
    }

    [HttpGet("bills/{billId}/receipt")]
    public async Task<IActionResult> DownloadBillReceipt(
        string billId,
        CancellationToken ct)
    {
        var receipt = await _service.GetBillReceiptAsync(
            billId, ct);

        return receipt is null
            ? NotFound()
            : GenerateReceipt(receipt);
    }

    [HttpGet("bills/{billId}/receipt-availability")]
    public async Task<IActionResult> GetReceiptAvailability(
        string billId,
        CancellationToken ct)
    {
        var receipt = await _service.GetBillReceiptAsync(
            billId, ct);

        return Ok(new
        {
            available = receipt is not null
        });
    }

    private IActionResult GenerateReceipt(
        PaymentReceiptData receipt)
    {
        var baseUrl =
            _configuration["Receipts:VerificationBaseUrl"];

        if (!Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttps
                && !(baseUri.Scheme == Uri.UriSchemeHttp
                    && baseUri.IsLoopback))
            || !string.IsNullOrEmpty(baseUri.Query)
            || !string.IsNullOrEmpty(baseUri.Fragment))
        {
            return Problem(
                statusCode: 503,
                title: "Receipt verification URL is not configured.");
        }

        var verificationUrl =
            baseUrl!.TrimEnd('/')
            + "/verify-receipt/"
            + Uri.EscapeDataString(receipt.ReceiptNumber);

        var bytes = PaymentReceiptWriter.Write(
            receipt,
            verificationUrl);

        return File(
            bytes,
            "application/pdf",
            $"receipt-{receipt.PaymentId}.pdf");
    }
}
