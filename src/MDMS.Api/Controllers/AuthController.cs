using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Auth;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MDMS.Api.Services.Implementations;

namespace MDMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    private readonly AuditEventWriter _auditWriter;

    public AuthController(
        IAuthService authService,
        AuditEventWriter auditWriter)
    {
        _authService = authService;
        _auditWriter = auditWriter;
    }

    [AllowAnonymous]
[EnableRateLimiting("login")]
[HttpPost("login")]
public async Task<ActionResult<LoginResponse>> Login(
    [FromBody] LoginRequest request,
    CancellationToken ct)
{
    try
    {
        var response = await _authService
            .LoginAsync(request, ct);

        return Ok(response);
    }
    catch (AuthenticationFailedException)
    {
        await _auditWriter.WriteAsync(
            actorId: null,
            zoneId: null,
            action: "Login",
            resourceType: "Authentication",
            resourceId: "Unverified",
            description: "Invalid login credentials.",
            result: "Failed");

        throw;
    }
    catch (ForbiddenException)
    {
        await _auditWriter.WriteAsync(
            actorId: null,
            zoneId: null,
            action: "Login",
            resourceType: "Authentication",
            resourceId: "Unverified",
            description: "Login denied by account policy.",
            result: "Failed");

        throw;
    }
}

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthUserDto>> GetMe(
        CancellationToken ct)
    {
        var userId = User
            .FindFirst(AuthClaims.UserId)?
            .Value;

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new AuthenticationFailedException(
                "Invalid user identity.");
        }

        var user = await _authService
            .GetMeAsync(userId, ct);

        return Ok(user);
    }
}