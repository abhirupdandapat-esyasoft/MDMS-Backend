using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Meters;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/meters")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class MeterManagementController
    : ControllerBase
{
    private readonly IMeterManagementService _service;

    public MeterManagementController(
        IMeterManagementService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
    [RequirePermission(PermissionCatalog.MetersCreate)]
    public async Task<IActionResult> Create(
        CreateMeterRequest request,
        CancellationToken ct)
    {
        var result = await _service.CreateAsync(
            request, ct);

        return Created(
            $"/api/meters/{result.Id}",
            result);
    }

    [HttpPut("{id}")]
[RequirePermission(
    PermissionCatalog.MetersUpdate)]
    public async Task<IActionResult> Update(
        string id,
        MeterDetailsRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.UpdateAsync(
                id, request, ct));
    }

    [HttpPatch("{id}/status")]
[RequirePermission(
    PermissionCatalog.MetersDeactivate)]
    public async Task<IActionResult> SetStatus(
        string id,
        MeterStatusRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.SetStatusAsync(
                id, request, ct));
    }
}