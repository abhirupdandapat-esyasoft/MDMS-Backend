using MDMS.Api.DTOs.Preferences;

namespace MDMS.Api.Services.Interfaces;

public interface IUserPreferenceService
{
    Task<UserPreferencesDto> GetAsync(
        CancellationToken ct = default);

    Task<UserPreferencesDto> UpdateAsync(
        UpdatePreferencesRequest request,
        CancellationToken ct = default);
}