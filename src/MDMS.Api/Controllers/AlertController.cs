using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Alerts;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/alerts")]
[Authorize(Policy = AuthPolicies.Administrator)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AlertController : ControllerBase
{
    private readonly IAlertService _service;

    public AlertController(
        IAlertService service)
    {
        _service = service;
    }

    [HttpGet("{id}/lifecycle")]
    public async Task<IActionResult> GetLifecycle(
        string id,
        CancellationToken ct)
    {
        var result = await _service.GetDetailsAsync(
            id,
            ct);

        return Ok(result);
    }

    [HttpPatch("{id}/acknowledge")]
    [RequirePermission(
    PermissionCatalog.AlertsManage)]
    public async Task<IActionResult> Acknowledge(
        string id,
        CancellationToken ct)
    {
        try
        {
            await _service.AcknowledgeAsync(id, ct);

            return NoContent();
        }
        catch (AlertTransitionException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
    }

    [HttpPatch("{id}/resolve")]
    [RequirePermission(
    PermissionCatalog.AlertsManage)]
    public async Task<IActionResult> Resolve(
        string id,
        [FromBody] ResolveAlertRequest request,
        CancellationToken ct)
    {
        try
        {
            await _service.ResolveAsync(
                id,
                request.Note,
                ct);

            return NoContent();
        }
        catch (AlertTransitionException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
    }
}