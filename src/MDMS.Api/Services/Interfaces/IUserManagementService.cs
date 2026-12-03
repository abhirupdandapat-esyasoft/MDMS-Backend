using MDMS.Api.DTOs.Users;

namespace MDMS.Api.Services.Interfaces;

public interface IUserManagementService
{
    Task<UserWriteResult> UpdateAsync(
        string userId,
        UpdateUserRequest request,
        CancellationToken ct = default);

    Task<UserWriteResult> SetStatusAsync(
        string userId,
        UserStatusRequest request,
        CancellationToken ct = default);
}