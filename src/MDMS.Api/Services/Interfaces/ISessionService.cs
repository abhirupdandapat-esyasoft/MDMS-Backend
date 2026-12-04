using MDMS.Api.DTOs.Auth;
using MDMS.Api.Models;

namespace MDMS.Api.Services.Interfaces;

public interface ISessionService
{
    Task CreateAsync(
        User user,
        Guid sessionId,
        CancellationToken ct = default);

    Task<SessionStatusDto?> GetStatusAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default);

    Task<SessionStatusDto?> RecordActivityAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default);

    Task RevokeAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default);
}