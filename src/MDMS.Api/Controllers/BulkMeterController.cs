using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Meters;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/meters/bulk")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class BulkMeterController : ControllerBase
{
    private readonly IBulkMeterService _service;

    public BulkMeterController(
        IBulkMeterService service)
    {
        _service = service;
    }

    [HttpPost("deactivate")]
    [RequirePermission(
    PermissionCatalog.MetersDeactivate)]
    public async Task<IActionResult> Deactivate(
        BulkDeactivateRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.DeactivateAsync(
                request, ct));
    }
}