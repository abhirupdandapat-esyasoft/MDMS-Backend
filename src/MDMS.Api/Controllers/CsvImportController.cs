using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Imports;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Api.Services.Implementations;
using MDMS.Api.Enums;
namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/imports")]
[Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
[RequirePermission(
    PermissionCatalog.ImportsManage)]
[RequestSizeLimit(2097152)]
public sealed class CsvImportController : ControllerBase
{
    private readonly ICsvImportService _service;

    private readonly PermissionService _permissions;

    public CsvImportController(
        ICsvImportService service,
        PermissionService permissions)
    {
        _service = service;
        _permissions = permissions;
    }

    [HttpPost("{kind}/preview")]
    public async Task<IActionResult> Preview(
        string kind,
        CsvImportRequest request,
        CancellationToken ct)
    {
        if (!await CanImportAsync(kind, ct))
{
    return Forbid();
}
        return Ok(await _service.ProcessAsync(
            kind, request.Csv, false, ct));
    }

    [HttpPost("{kind}/commit")]
    public async Task<IActionResult> Commit(
        string kind,
        CsvImportRequest request,
        CancellationToken ct)
    {
        if (!await CanImportAsync(kind, ct))
{
    return Forbid();
}
        return Ok(await _service.ProcessAsync(
            kind, request.Csv, true, ct));
    }

    private async Task<bool> CanImportAsync(
    string kind,
    CancellationToken ct)
{
    var permission = kind.ToLowerInvariant() switch
    {
        "customers" =>
            PermissionCatalog.CustomersCreate,

        "meters" =>
            PermissionCatalog.MetersCreate,

        _ => null
    };

    if (permission is null)
    {
        return false;
    }

    return await _permissions.IsAllowedAsync(
        UserRole.ZoneAdmin,
        permission,
        ct);
}
}

