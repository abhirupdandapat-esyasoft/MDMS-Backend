using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;
[EnableRateLimiting("receipt-verification")]
[ApiController]
[AllowAnonymous]
[Route("api/receipts")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class ReceiptVerificationController
    : ControllerBase
{
    private readonly IPaymentHistoryService _service;

    public ReceiptVerificationController(
        IPaymentHistoryService service)
    {
        _service = service;
    }

    [HttpGet("verify/{receiptNumber}")]
    public async Task<IActionResult> Verify(
        string receiptNumber,
        CancellationToken ct)
    {
        var result = await _service.VerifyReceiptAsync(
            receiptNumber, ct);

        if (result is null)
        {
            return NotFound(new
            {
                valid = false,
                message = "Receipt could not be verified."
            });
        }

        return Ok(result);
    }
}