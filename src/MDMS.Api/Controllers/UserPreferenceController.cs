using MDMS.Api.DTOs.Preferences;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile/preferences")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class UserPreferenceController
    : ControllerBase
{
    private readonly IUserPreferenceService _service;

    public UserPreferenceController(
        IUserPreferenceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<UserPreferencesDto>>
        Get(CancellationToken ct)
    {
        return Ok(
            await _service.GetAsync(ct));
    }

    [HttpPatch]
    public async Task<ActionResult<UserPreferencesDto>>
        Update(
            UpdatePreferencesRequest request,
            CancellationToken ct)
    {
        return Ok(
            await _service.UpdateAsync(
                request,
                ct));
    }
}