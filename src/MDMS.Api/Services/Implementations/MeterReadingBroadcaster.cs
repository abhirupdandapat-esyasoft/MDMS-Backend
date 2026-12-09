using MDMS.Api.Data;
using MDMS.Api.DTOs.LiveReadings;
using MDMS.Api.Enums;
using MDMS.Api.Hubs;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class MeterReadingBroadcaster
    : IMeterReadingBroadcaster
{
    private readonly IHubContext<MeterHub> _hubContext;

    private readonly ApplicationDbContext _db;

    public MeterReadingBroadcaster(
        IHubContext<MeterHub> hubContext,
        ApplicationDbContext db)
    {
        _hubContext = hubContext;
        _db = db;
    }

    public async Task BroadcastAsync(
        IReadOnlyCollection<LiveMeterReadingEnvelope> readings,
        CancellationToken cancellationToken = default)
    {
        if (readings.Count == 0)
        {
            return;
        }

        var meterIds = readings
            .Select(x => x.Reading.MeterId)
            .Distinct()
            .ToArray();

        var meters = await _db.Meters
            .AsNoTracking()
            .Where(x => meterIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                x.OwnerId,
                x.ZoneId,
                OwnerZoneId = x.Owner.ZoneId,
                OwnerRole = x.Owner.Role,
                OwnerActive = x.Owner.IsActive,
                ZoneActive = x.Zone.IsActive
            })
            .ToDictionaryAsync(
                x => x.Id,
                cancellationToken);

        var batches =
            new Dictionary<string, List<LiveMeterReadingDto>>(
                StringComparer.Ordinal);

        foreach (var envelope in readings)
        {
            var reading = envelope.Reading;

            if (!meters.TryGetValue(
                    reading.MeterId,
                    out var meter))
            {
                continue;
            }

            if (meter.ZoneId != reading.ZoneId ||
                meter.OwnerId != envelope.OwnerId)
            {
                continue;
            }

            AddReading(
                batches,
                MeterHubGroups.Enterprise,
                reading);

            if (!meter.ZoneActive ||
                meter.OwnerZoneId != meter.ZoneId ||
                meter.OwnerRole != UserRole.EndUser)
            {
                continue;
            }

            AddReading(
                batches,
                MeterHubGroups.Zone(meter.ZoneId),
                reading);

            if (meter.OwnerActive)
            {
                AddReading(
                    batches,
                    MeterHubGroups.Customer(
                        meter.ZoneId,
                        meter.OwnerId),
                    reading);
            }
        }

        foreach (var batch in batches)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            await _hubContext.Clients
                .Group(batch.Key)
                .SendAsync(
                    "MeterReadingsReceived",
                    batch.Value,
                    cancellationToken);
        }
    }

    private static void AddReading(
        Dictionary<string, List<LiveMeterReadingDto>> batches,
        string group,
        LiveMeterReadingDto reading)
    {
        if (!batches.TryGetValue(
                group,
                out var groupReadings))
        {
            groupReadings =
                new List<LiveMeterReadingDto>();

            batches[group] = groupReadings;
        }

        groupReadings.Add(reading);
    }
}