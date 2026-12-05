namespace MDMS.Api.DTOs.Preferences;

public sealed record UserPreferencesDto(
    string Theme,
    string Language);

public sealed record UpdatePreferencesRequest(
    string? Theme = null,
    string? Language = null);