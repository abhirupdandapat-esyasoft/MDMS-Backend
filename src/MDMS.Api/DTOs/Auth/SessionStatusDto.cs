namespace MDMS.Api.DTOs.Auth;

public sealed record SessionStatusDto(
    int TimeoutMinutes,
    DateTime LastActivityAt,
    DateTime ExpiresAt,
    DateTime ServerTime);