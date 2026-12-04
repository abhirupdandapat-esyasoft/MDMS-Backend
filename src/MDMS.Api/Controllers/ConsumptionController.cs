using MDMS.Api.DTOs.Analytics;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/analytics")]
[Authorize]
public sealed class ConsumptionController
    : ControllerBase
{
    private readonly IConsumptionService _service;

    public ConsumptionController(
        IConsumptionService service)
    {
        _service = service;
    }

    [HttpPost("consumption")]
    public async Task<IActionResult> Consumption(
        ConsumptionRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.GetAsync(
                request, ct));
    }
}