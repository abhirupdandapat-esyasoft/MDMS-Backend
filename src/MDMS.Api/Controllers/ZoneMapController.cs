using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/analytics/zone-map")]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
public sealed class ZoneMapController
    : ControllerBase
{
    private readonly IZoneMapService _service;

    public ZoneMapController(
        IZoneMapService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string? month,
        CancellationToken ct)
    {
        return Ok(
            await _service.GetAsync(
                month, ct));
    }
}