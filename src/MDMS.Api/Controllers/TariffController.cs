
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/billing/tariff")]
public sealed class TariffController : ControllerBase
{
    private readonly ITariffService _tariffService;

    public TariffController(
        ITariffService tariffService)
    {
        _tariffService = tariffService;
    }

    [HttpGet]
    public ActionResult<TariffDefinitionDto>
        GetDefinition()
    {
        return Ok(
            _tariffService.GetDefinition());
    }

    [HttpPost("calculate")]
    public ActionResult<TariffBreakdownDto>
        Calculate(
            [FromBody] CalculateTariffRequest request)
    {
        if (request.ConsumptionKwh is not decimal units)
        {
            return BadRequest(
                "Consumption is required.");
        }

        var result = _tariffService.Calculate(
            units,
            request.IsOverdue);

        return Ok(result);
    }
}
