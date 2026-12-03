using MDMS.Api.DTOs.Settings;

namespace MDMS.Api.Services.Interfaces;

public interface IProfileSettingsService
{
    Task<SettingsWriteResult> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken ct = default);

    Task<SettingsWriteResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken ct = default);

    Task<SettingsWriteResult> UpdateNotificationsAsync(
        NotificationPreferencesRequest request,
        CancellationToken ct = default);

    Task<SettingsWriteResult> UpdateZoneSettingsAsync(
        UpdateZoneSettingsRequest request,
        CancellationToken ct = default);

    Task<SettingsWriteResult> UpdateEnterpriseSettingsAsync(
        UpdateEnterpriseSettingsRequest request,
        CancellationToken ct = default);
}