using System.Text.Json;

using MDMS.Api.Data;
using MDMS.Contracts.Commands;

using MDMS.Worker.Configuration;
using MDMS.Worker.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Worker.Services;

public sealed class MeterCommandExecutor
    : IMeterCommandExecutor
{
    private readonly ApplicationDbContext _context;

    private readonly WorkerOptions _options;

    public MeterCommandExecutor(
        ApplicationDbContext context,
        IOptions<WorkerOptions> options)
    {
        _context = context;

        _options = options.Value;
    }

    public async Task<CommandExecutionResult> ExecuteAsync(
        string meterId,
        MeterCommandType commandType,
        CancellationToken cancellationToken)
    {
        var meter = await _context.Meters
            .AsNoTracking()
            .Where(x => x.Id == meterId)
            .Select(x => new
            {
                x.Id,
                x.MeterNumber,
                x.IsActive,
                x.LastReadingAt,

                ZoneActive = x.Zone.IsActive,

                OwnerActive = x.Owner.IsActive,

                OwnerZoneId = x.Owner.ZoneId,

                x.ZoneId
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (meter is null)
        {
            return CommandExecutionResult.Failed(
                "Meter does not exist.");
        }

        if (!meter.IsActive)
        {
            return CommandExecutionResult.Failed(
                "Meter is inactive.");
        }

        if (!meter.ZoneActive || !meter.OwnerActive)
        {
            return CommandExecutionResult.Failed(
                "Meter zone or owner is inactive.");
        }

        if (meter.OwnerZoneId != meter.ZoneId)
        {
            return CommandExecutionResult.Failed(
                "Meter ownership scope is invalid.");
        }

        return commandType switch
        {
            MeterCommandType.PingMeter =>
                ExecutePing(
                    meter.Id,
                    meter.MeterNumber,
                    meter.LastReadingAt),

            MeterCommandType.RequestLatestReading =>
                await ExecuteLatestReadingAsync(
                    meter.Id,
                    meter.MeterNumber,
                    cancellationToken),

            _ => CommandExecutionResult.Failed(
                "Unsupported command type.")
        };
    }

    private CommandExecutionResult ExecutePing(
        string meterId,
        string meterNumber,
        DateTime? lastReadingAt)
    {
        var now = DateTime.UtcNow;

        var reachable =
            lastReadingAt.HasValue

            && lastReadingAt.Value <= now

            && lastReadingAt.Value >=
                now.AddMinutes(
                    -_options.PingFreshnessMinutes);

        if (!reachable)
        {
            return CommandExecutionResult.Failed(
                "Meter has no recent reading and " +
                "is considered unreachable by the simulator.");
        }

        var result = JsonSerializer.Serialize(
            new
            {
                meterId,

                meterNumber,

                reachable = true,

                simulated = true,

                lastReadingAt,

                checkedAt = now,

                message =
                    "Simulated meter ping successful."
            });

        return CommandExecutionResult.Succeeded(
            result);
    }

    private async Task<CommandExecutionResult>
        ExecuteLatestReadingAsync(
            string meterId,
            string meterNumber,
            CancellationToken cancellationToken)
    {
        var reading = await _context.MeterReadings
            .AsNoTracking()
            .Where(x => x.MeterId == meterId)
            .OrderByDescending(x => x.Timestamp)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Timestamp,
                x.ConsumptionKwh,
                x.CumulativeReading
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (reading is null)
        {
            return CommandExecutionResult.Failed(
                "No stored meter reading is available.");
        }

        var result = JsonSerializer.Serialize(
            new
            {
                meterId,

                meterNumber,

                readingId = reading.Id,

                timestamp = reading.Timestamp,

                consumptionKwh =
                    reading.ConsumptionKwh,

                cumulativeReading =
                    reading.CumulativeReading,

                source = "PostgreSQL",

                retrievedAt = DateTime.UtcNow
            });

        return CommandExecutionResult.Succeeded(
            result);
    }
}
