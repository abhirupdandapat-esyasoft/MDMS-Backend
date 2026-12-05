using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Preferences;
using MDMS.Api.Enums;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class UserPreferenceService
    : IUserPreferenceService
{
    private readonly ApplicationDbContext _context;

    private readonly ICurrentUserService _currentUser;

    public UserPreferenceService(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<UserPreferencesDto> GetAsync(
        CancellationToken ct = default)
    {
        var userId =
            _currentUser.GetRequired().UserId;

        var settings = await _context.UserSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.UserId == userId,
                ct);

        if (settings is null)
        {
            return new UserPreferencesDto(
                "system",
                "en");
        }

        return new UserPreferencesDto(
            settings.Theme
                .ToString()
                .ToLowerInvariant(),

            settings.Language == "hi"
                ? "hi"
                : "en");
    }

    public async Task<UserPreferencesDto> UpdateAsync(
        UpdatePreferencesRequest request,
        CancellationToken ct = default)
    {
        var userId =
            _currentUser.GetRequired().UserId;

        ThemeMode? theme = null;

        string? language = null;

        if (request.Theme is not null)
        {
            theme = request.Theme
                .Trim()
                .ToLowerInvariant() switch
            {
                "light" => ThemeMode.Light,

                "dark" => ThemeMode.Dark,

                "system" => ThemeMode.System,

                _ => throw new RequestValidationException(
                    "Theme must be light, dark or system.")
            };
        }

        if (request.Language is not null)
        {
            language = request.Language
                .Trim()
                .ToLowerInvariant();

            if (language is not ("en" or "hi"))
            {
                throw new RequestValidationException(
                    "Language must be en or hi.");
            }
        }

        if (theme is null && language is null)
        {
            throw new RequestValidationException(
                "Provide at least one preference.");
        }

        var themeValue =
            (theme ?? ThemeMode.System).ToString();

        var languageValue =
            language ?? "en";

        var updateTheme =
            theme.HasValue;

        var updateLanguage =
            language is not null;

        var now = DateTime.UtcNow;

        await _context.Database
            .ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO user_settings
                (
                    "UserId",
                    "Theme",
                    "Language",
                    "EmailNotifications",
                    "SmsNotifications",
                    "UpdatedAt"
                )
                VALUES
                (
                    {userId},
                    {themeValue},
                    {languageValue},
                    TRUE,
                    FALSE,
                    {now}
                )
                ON CONFLICT ("UserId")
                DO UPDATE SET
                    "Theme" =
                        CASE
                            WHEN {updateTheme}
                            THEN EXCLUDED."Theme"
                            ELSE user_settings."Theme"
                        END,
                    "Language" =
                        CASE
                            WHEN {updateLanguage}
                            THEN EXCLUDED."Language"
                            ELSE user_settings."Language"
                        END,
                    "UpdatedAt" = EXCLUDED."UpdatedAt"
                """,
                ct);

        return await GetAsync(ct);
    }
}