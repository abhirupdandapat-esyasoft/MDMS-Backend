using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Zones;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/zones")]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
public sealed class ZoneManagementController
    : ControllerBase
{
    private readonly IZoneManagementService _service;

    public ZoneManagementController(
        IZoneManagementService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateZoneRequest request,
        CancellationToken ct)
    {
        var result = await _service.CreateAsync(
            request, ct);

        return Created(
            $"/api/zones/{result.Id}",
            result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        ZoneDetailsRequest request,
        CancellationToken ct)
    {
        var result = await _service.UpdateAsync(
            id, request, ct);

        return Ok(result);
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> SetStatus(
        string id,
        ZoneStatusRequest request,
        CancellationToken ct)
    {
        var result = await _service.SetStatusAsync(
            id, request, ct);

        return Ok(result);
    }
}