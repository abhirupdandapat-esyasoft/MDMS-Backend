using MDMS.Api.Models;

namespace MDMS.Api.Services.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateToken(
        User user,
        Guid sessionId);
}