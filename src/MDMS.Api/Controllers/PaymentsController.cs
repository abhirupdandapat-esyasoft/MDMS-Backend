
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.CustomerOnly)]
[Route("api/payments")]
public sealed class PaymentsController
    : ControllerBase
{
    private readonly IPaymentService _service;

    public PaymentsController(
        IPaymentService service)
    {
        _service = service;
    }

    [HttpPost("orders")]
    [RequirePermission(
    PermissionCatalog.PaymentsCreate)]
    public async Task<
        ActionResult<PaymentOrderResponse>>
        CreateOrder(
            [FromBody]
            CreatePaymentOrderRequest request,
            CancellationToken ct)
    {
        try
        {
            var result =
                await _service.CreateOrderAsync(
                    request,
                    ct);

            if (result.Reused)
            {
                return Ok(result);
            }

            return CreatedAtAction(
                nameof(GetOrder),
                new { orderId = result.Id },
                result);
        }
        catch (PaymentOperationException ex)
        {
            return Problem(
                statusCode: ex.StatusCode,
                title: "Payment operation failed",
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

    [HttpGet("orders/{orderId}")]
    public async Task<
        ActionResult<PaymentOrderStatusResponse>>
        GetOrder(
            string orderId,
            CancellationToken ct)
    {
        try
        {
            var result =
                await _service.GetOrderAsync(
                    orderId,
                    ct);

            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (PaymentOperationException ex)
        {
            return Problem(
                statusCode: ex.StatusCode,
                title: "Payment operation failed",
                detail: ex.Message);
        }
    }
}
