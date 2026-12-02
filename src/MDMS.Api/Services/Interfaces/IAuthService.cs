using MDMS.Api.DTOs.Auth;

namespace MDMS.Api.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken ct = default);

    Task<AuthUserDto> GetMeAsync(
        string userId,
        CancellationToken ct = default);
}