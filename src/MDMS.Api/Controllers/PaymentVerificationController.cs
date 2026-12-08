using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Services.Implementations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.CustomerOnly)]
[Route("api/payments")]
public sealed class PaymentVerificationController
    : ControllerBase
{
    private readonly PaymentSettlementService _service;

    public PaymentVerificationController(
        PaymentSettlementService service)
    {
        _service = service;
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(
        VerifyPaymentRequest request,
        CancellationToken ct)
    {
        try
        {
            return Ok(
                await _service.VerifyCheckoutAsync(request, ct));
        }
        catch (PaymentOperationException ex)
        {
            return Problem(
                statusCode: ex.StatusCode,
                title: "Payment verification failed",
                detail: ex.Message);
        }
        catch (PaymentGatewayException ex)
        {
            return Problem(
                statusCode: 502,
                title: "Payment gateway error",
                detail: ex.Message);
        }
    }

    [HttpPost("orders/{orderId}/reconcile")]
    public async Task<IActionResult> Reconcile(
        string orderId,
        CancellationToken ct)
    {
        try
        {
            return Ok(
                await _service.ReconcileAsync(orderId, ct));
        }
        catch (PaymentOperationException ex)
        {
            return Problem(
                statusCode: ex.StatusCode,
                title: "Payment reconciliation",
                detail: ex.Message);
        }
        catch (PaymentGatewayException ex)
        {
            return Problem(
                statusCode: 502,
                title: "Payment gateway error",
                detail: ex.Message);
        }
    }
}