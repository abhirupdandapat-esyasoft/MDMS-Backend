
using MDMS.Api.Authorization;
using MDMS.Api.Common.Billing;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
[Route("api/billing")]
public sealed class BillingController : ControllerBase
{
    private readonly IBillGenerationService _service;
    private readonly ReadAccessScope _scope;

    public BillingController(
        IBillGenerationService service,
        ReadAccessScope scope)
    {
        _service = service;
        _scope = scope;
    }

    [HttpPost("generate")]
    public async Task<ActionResult<BillGenerationResultDto>>
        Generate(
            [FromBody] GenerateBillsRequest request,
            CancellationToken ct)
    {
        var period = BillingPeriod.Create(
            request.Year,
            request.Month);

        if (period.End >= BillingPeriod.Today())
        {
            return BadRequest(new
            {
                message =
                    "Only completed billing months can be generated."
            });
        }

        var result = await _service.GenerateAsync(
            request.Year,
            request.Month,
            _scope.Actor.UserId,
            ct);

        return Ok(result);
    }
}
