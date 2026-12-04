
using MDMS.Api.Authorization;
using MDMS.Api.Enums;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Auth;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;

    private readonly IPasswordHasher<User> _passwordHasher;

    private readonly IJwtTokenService _jwtTokenService;

    private readonly ISessionService _sessionService;

   public AuthService(
    IUnitOfWork unitOfWork,
    IPasswordHasher<User> passwordHasher,
    IJwtTokenService jwtTokenService,
    ISessionService sessionService)
{
    _unitOfWork = unitOfWork;
    _passwordHasher = passwordHasher;
    _jwtTokenService = jwtTokenService;
    _sessionService = sessionService;
}

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken ct = default)
    {
        var email = request.Email.Trim();

        var user = await _unitOfWork.Users
            .FindByEmailAsync(email, ct: ct);

        if (user is null)
        {
            throw new AuthenticationFailedException(
                "No account found with this email address.");
        }

        var verificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

        if (verificationResult ==
            PasswordVerificationResult.Failed)
        {
            throw new AuthenticationFailedException(
                "Incorrect password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException(
                "Your account has been deactivated. "
                + "Please contact your administrator.");
        }

        if (user.Role != UserRole.EnterpriseAdmin
    && string.IsNullOrWhiteSpace(user.ZoneId))
{
    throw new ForbiddenException(
        "No zone is assigned to this account.");
}

        if (user.Role != UserRole.EnterpriseAdmin)
{
    var zoneActive = await _unitOfWork
        .GetRepository<Zone>()
        .Query()
        .AnyAsync(
            x => x.Id == user.ZoneId
                && x.IsActive,
            ct);

    if (!zoneActive)
    {
        throw new ForbiddenException(
            "Your assigned zone is inactive. "
            + "Please contact your administrator.");
    }
}
        var userDto = await MapUserAsync(user, ct);

        var sessionId = Guid.NewGuid();

        var (token, expiresAt) =
            _jwtTokenService.GenerateToken(
                user,
                sessionId);

        await _sessionService.CreateAsync(
            user,
            sessionId,
            ct);

        return new LoginResponse(
            AccessToken: token,
            TokenType: "Bearer",
            ExpiresAt: expiresAt,
            User: userDto);
    }

    public async Task<AuthUserDto> GetMeAsync(
        string userId,
        CancellationToken ct = default)
    {
        var user = await _unitOfWork.Users
            .Query()
            .SingleOrDefaultAsync(
                x => x.Id == userId,
                ct);

        if (user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException(
                "Your session is no longer valid.");
        }

        return await MapUserAsync(user, ct);
    }

    private async Task<AuthUserDto> MapUserAsync(
        User user,
        CancellationToken ct)
    {
       var meterCount = await _unitOfWork.Meters
    .Query()
    .CountAsync(
        x => x.OwnerId == user.Id
            &&
            (
                user.Role == UserRole.EnterpriseAdmin
                || x.ZoneId == user.ZoneId
            ),
        ct);

        return new AuthUserDto(
            Id: user.Id,
            Name: user.Name,
            Email: user.Email,
            Phone: user.Phone ?? "",
            Role: AuthClaims.RoleName(user.Role),
            ZoneId: user.ZoneId,
            Status: user.IsActive
                ? "Active"
                : "Deactivated",
            MeterCount: meterCount,
            MustChangePassword: user.MustChangePassword);
    }
}
