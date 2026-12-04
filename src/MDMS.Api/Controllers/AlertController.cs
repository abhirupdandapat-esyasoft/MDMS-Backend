using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/alerts")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class AlertController
    : ControllerBase
{
    private readonly IAlertService _service;

    public AlertController(
        IAlertService service)
    {
        _service = service;
    }

    [HttpPatch("{id}/resolve")]
    public async Task<IActionResult> Resolve(
        string id,
        CancellationToken ct)
    {
        await _service.ResolveAsync(id, ct);

        return NoContent();
    }
}