using MDMS.Api.Authorization;
using MDMS.Api.DTOs.LiveReadings;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class LiveMonitoringService
    : ILiveMonitoringService
{
    private readonly ReadAccessScope _scope;

    public LiveMonitoringService(
        ReadAccessScope scope)
    {
        _scope = scope;
    }

    public async Task<IReadOnlyList<LiveMeterOptionDto>>
        GetMetersAsync(
            string? search,
            CancellationToken cancellationToken = default)
    {
        var query = _scope.Meters()
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            query = query.Where(x =>
                x.MeterNumber.Contains(term));
        }

        return await query
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.MeterNumber)
            .ThenBy(x => x.Id)
            .Take(500)
            .Select(x => new LiveMeterOptionDto(
                x.Id,
                x.MeterNumber,
                x.ZoneId,
                x.TariffCategory,
                x.IsActive,
                x.LastReading,
                x.LastReadingAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<LiveMonitoringResponse?>
        GetRecentReadingsAsync(
            string meterId,
            int minutes,
            int limit,
            CancellationToken cancellationToken = default)
    {
        minutes = Math.Clamp(minutes, 1, 60);

        limit = Math.Clamp(limit, 1, 300);

        var meter = await _scope.Meters()
            .AsNoTracking()
            .Where(x => x.Id == meterId)
            .Select(x => new LiveMeterOptionDto(
                x.Id,
                x.MeterNumber,
                x.ZoneId,
                x.TariffCategory,
                x.IsActive,
                x.LastReading,
                x.LastReadingAt))
            .SingleOrDefaultAsync(cancellationToken);

        if (meter is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;

        var from = now.AddMinutes(-minutes);

        var rows = await _scope.MeterReadings()
            .AsNoTracking()
            .Where(x =>
                x.MeterId == meterId &&
                x.Timestamp >= from &&
                x.Timestamp <= now)
            .OrderByDescending(x => x.Timestamp)
            .ThenByDescending(x => x.Id)
            .Take(limit)
            .Select(x => new
            {
                x.Timestamp,
                x.ConsumptionKwh,
                x.CumulativeReading
            })
            .ToListAsync(cancellationToken);

        var readings = rows
            .OrderBy(x => x.Timestamp)
            .Select(x => new LiveMonitoringPointDto(
                meter.Id,
                meter.MeterNumber,
                meter.ZoneId,
                x.Timestamp,
                x.ConsumptionKwh,
                x.CumulativeReading,
                null,
                null,
                null))
            .ToList();

        return new LiveMonitoringResponse(
            meter,
            readings,
            now,
            minutes,
            limit);
    }
}