using System.Globalization;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Analytics;
using MDMS.Api.Enums;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class ZoneMapService
    : IZoneMapService
{
    private readonly ReadAccessScope _scope;

    public ZoneMapService(
        ReadAccessScope scope)
    {
        _scope = scope;
    }

    public async Task<ZoneMapResult> GetAsync(
        string? month,
        CancellationToken ct = default)
    {
        if (!_scope.Actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Enterprise access is required.");
        }

        var now = DateTime.UtcNow;

        var today = DateOnly.FromDateTime(
            now.AddMinutes(330));

        var currentMonth = new DateOnly(
            today.Year,
            today.Month,
            1);

        var selectedMonth = currentMonth;

        if (!string.IsNullOrWhiteSpace(month))
        {
            if (!DateOnly.TryParseExact(
                    $"{month}-01",
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out selectedMonth)
                || selectedMonth.Year < 1900
                || selectedMonth > currentMonth)
            {
                throw new RequestValidationException(
                    "Enter a valid month in yyyy-MM format.");
            }
        }

        var startUtc = selectedMonth
            .ToDateTime(
                TimeOnly.MinValue,
                DateTimeKind.Utc)
            .AddMinutes(-330);

        var endUtc = selectedMonth
            .AddMonths(1)
            .ToDateTime(
                TimeOnly.MinValue,
                DateTimeKind.Utc)
            .AddMinutes(-330);

        if (endUtc > now)
        {
            endUtc = now;
        }

        var zones = await _scope.Zones()
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Location,
                x.Latitude,
                x.Longitude,
                x.IsActive
            })
            .ToListAsync(ct);

        var users = await _scope.Users()
            .Where(x => x.ZoneId != null)
            .GroupBy(x => x.ZoneId)
            .Select(g => new
            {
                ZoneId = g.Key,

                Total = g.Count(),

                Active = g.Count(
                    x => x.IsActive)
            })
            .ToListAsync(ct);

        var consumption = await _scope.MeterReadings()
            .Where(x =>
                x.Timestamp >= startUtc
                && x.Timestamp < endUtc)

            .GroupBy(x => x.Meter.ZoneId)

            .Select(g => new
            {
                ZoneId = g.Key,

                Units = g.Sum(
                    x => x.ConsumptionKwh),

                ReadingCount = g.Count()
            })
            .ToListAsync(ct);

        var alerts = await _scope.Alerts()
            .Where(x =>
                x.Severity == AlertSeverity.Critical
                && x.Status != AlertStatus.Resolved)

            .GroupBy(x => x.ZoneId)

            .Select(g => new
            {
                ZoneId = g.Key,
                Count = g.Count()
            })
            .ToListAsync(ct);

        var usersByZone = users.ToDictionary(
            x => x.ZoneId!);

        var consumptionByZone =
            consumption.ToDictionary(
                x => x.ZoneId);

        var alertsByZone = alerts.ToDictionary(
            x => x.ZoneId);

        var result = zones.Select(zone =>
        {
            var userStats =
                usersByZone.GetValueOrDefault(
                    zone.Id);

            var readingStats =
                consumptionByZone.GetValueOrDefault(
                    zone.Id);

            var alertStats =
                alertsByZone.GetValueOrDefault(
                    zone.Id);

            return new ZoneMapPoint(
                zone.Id,
                zone.Name,
                zone.Location,
                zone.Latitude,
                zone.Longitude,
                zone.IsActive,

                userStats?.Total ?? 0,

                userStats?.Active ?? 0,

                readingStats?.Units,

                readingStats?.ReadingCount ?? 0,

                alertStats?.Count ?? 0);
        }).ToList();

        return new ZoneMapResult(
            selectedMonth.ToString(
                "yyyy-MM",
                CultureInfo.InvariantCulture),

            result);
    }
}