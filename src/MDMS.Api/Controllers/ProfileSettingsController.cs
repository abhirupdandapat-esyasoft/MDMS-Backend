using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Settings;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class ProfileSettingsController
    : ControllerBase
{
    private readonly IProfileSettingsService _service;

    public ProfileSettingsController(
        IProfileSettingsService service)
    {
        _service = service;
    }

    [HttpPut("profile")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> UpdateProfile(
        UpdateProfileRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.UpdateProfileAsync(
            request, ct));
    }

    [HttpPut("profile/password")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.ChangePasswordAsync(
            request, ct));
    }

    [HttpPut("profile/notifications")]
    public async Task<IActionResult> UpdateNotifications(
        NotificationPreferencesRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.UpdateNotificationsAsync(
            request, ct));
    }

    [HttpPut("settings/zone")]
    [Authorize(Policy = AuthPolicies.ZoneAdminOnly)]
    [RequirePermission(
    PermissionCatalog.ZoneSettingsUpdate)]
    public async Task<IActionResult> UpdateZoneSettings(
        UpdateZoneSettingsRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.UpdateZoneSettingsAsync(
            request, ct));
    }

    [HttpPut("settings/enterprise")]
    [Authorize(Policy = AuthPolicies.EnterpriseOnly)]
    public async Task<IActionResult> UpdateEnterpriseSettings(
        UpdateEnterpriseSettingsRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.UpdateEnterpriseSettingsAsync(
            request, ct));
    }
}