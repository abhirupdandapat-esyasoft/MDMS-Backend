using MDMS.Api.DTOs.Auth;

namespace MDMS.Api.Services.Interfaces;

public interface IPasswordResetService
{
    Task SendResetLinkAsync(
        string email,
        bool useRazorPages,
        CancellationToken ct = default);

    Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken ct = default);
}