namespace MDMS.Api.DTOs.Auth;

public sealed record AuthUserDto(
    string Id,
    string Name,
    string Email,
    string Phone,
    string Role,
    string? ZoneId,
    string Status,
    int MeterCount,
    bool MustChangePassword
);