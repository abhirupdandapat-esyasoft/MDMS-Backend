using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Customers;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
public sealed class CustomerManagementController
    : ControllerBase
{
    private readonly ICustomerManagementService _service;

    public CustomerManagementController(
        ICustomerManagementService service)
    {
        _service = service;
    }

    [HttpPost]
    [RequirePermission(
    PermissionCatalog.CustomersCreate)]
    public async Task<IActionResult> Create(
        CustomerDetailsRequest request,
        CancellationToken ct)
    {
        var result = await _service.CreateAsync(
            request, ct);

        return Created(
            $"/api/users/{result.Id}",
            result);
    }

    [HttpPut("{id}")]
    [RequirePermission(
    PermissionCatalog.CustomersUpdate)]
    public async Task<IActionResult> Update(
        string id,
        CustomerDetailsRequest request,
        CancellationToken ct)
    {
        var result = await _service.UpdateAsync(
            id, request, ct);

        return Ok(result);
    }

    [HttpPatch("{id}/status")]
    [RequirePermission(
    PermissionCatalog.CustomersStatus)]
    public async Task<IActionResult> SetStatus(
        string id,
        CustomerStatusRequest request,
        CancellationToken ct)
    {
        var result = await _service.SetStatusAsync(
            id, request, ct);

        return Ok(result);
    }
}