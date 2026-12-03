using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Users;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
public sealed class UserManagementController
    : ControllerBase
{
    private readonly IUserManagementService _service;

    public UserManagementController(
        IUserManagementService service)
    {
        _service = service;
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        UpdateUserRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.UpdateAsync(
                id, request, ct));
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> SetStatus(
        string id,
        UserStatusRequest request,
        CancellationToken ct)
    {
        return Ok(
            await _service.SetStatusAsync(
                id, request, ct));
    }
}