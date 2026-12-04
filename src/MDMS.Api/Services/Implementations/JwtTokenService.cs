using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MDMS.Api.Authorization;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace MDMS.Api.Services.Implementations;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(JwtOptions options)
    {
        _options = options;
    }

    public (string Token, DateTime ExpiresAt)
    GenerateToken(
        User user,
        Guid sessionId)
    {
        var now = DateTime.UtcNow;

        var expiresAt = now.AddMinutes(
            _options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(AuthClaims.UserId, user.Id),

            new(
                AuthClaims.SessionId,
                sessionId.ToString()),

            new(AuthClaims.Name, user.Name),

            new(AuthClaims.Email, user.Email),

            new(
                AuthClaims.Role,
                AuthClaims.RoleName(user.Role)),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            new(
                JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now)
                    .ToUnixTimeSeconds()
                    .ToString(),
                ClaimValueTypes.Integer64),

            new (
                PasswordVersion.ClaimType,
                PasswordVersion.Create(user.PasswordHash))
            };

        if (!string.IsNullOrWhiteSpace(user.ZoneId))
        {
            claims.Add(
                new Claim(
                    AuthClaims.ZoneId,
                    user.ZoneId));
        }

        var signingKey = new SymmetricSecurityKey(
            _options.SigningKey);

        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var token = new JwtSecurityTokenHandler()
            .WriteToken(jwt);

        return (token, expiresAt);
    }
}