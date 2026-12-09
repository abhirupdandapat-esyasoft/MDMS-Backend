using MDMS.Api.Common.Alerts;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Alerts;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Npgsql;
using MDMS.Api.Common.Notifications;

namespace MDMS.Api.Services.Implementations;

public sealed class AutomaticAlertService
    : IAutomaticAlertService
{
    private readonly ApplicationDbContext _context;

    private readonly AlertEngineOptions _options;

    private readonly ILogger<AutomaticAlertService> _logger;

    private static readonly SemaphoreSlim EvaluationGate =
        new(1, 1);

    public AutomaticAlertService(
        ApplicationDbContext context,
        IOptions<AlertEngineOptions> options,
        ILogger<AutomaticAlertService> logger)
    {
        _context = context;

        _options = options.Value;

        _logger = logger;
    }

    public async Task<AlertEvaluationResult> EvaluateAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var acquired = await EvaluationGate.WaitAsync(
            0,
            cancellationToken);

        if (!acquired)
        {
            return new AlertEvaluationResult(
                now,
                0,
                0,
                0,
                0,
                0,
                true);
        }

        try
        {
            return await EvaluateMetersAsync(
                now,
                cancellationToken);
        }
        finally
        {
            EvaluationGate.Release();
        }
    }

    private async Task<AlertEvaluationResult>
        EvaluateMetersAsync(
            DateTime now,
            CancellationToken ct)
    {
        var evaluated = 0;

        var violations = 0;

        var created = 0;

        var updated = 0;

        var failed = 0;

        var consumptionFrom = now.AddHours(
            -_options.ConsumptionWindowHours);

        var frequencyFrom = now.AddSeconds(
            -_options.FrequencyWindowSeconds);

        var minimumHistoryDate = now.AddHours(
            -_options.MinimumHistoryHours);

        var zoneSettings = await _context.ZoneSettings
            .AsNoTracking()
            .ToDictionaryAsync(
                x => x.ZoneId,
                ct);

        var offset = 0;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            var meters = await _context.Meters
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.Id)
                .Skip(offset)
                .Take(_options.BatchSize)
                .ToListAsync(ct);

            if (meters.Count == 0)
            {
                break;
            }

            offset += meters.Count;

            var meterIds = meters
                .Select(x => x.Id)
                .ToList();

            var consumption = await _context.MeterReadings
                .AsNoTracking()
                .Where(x =>
                    meterIds.Contains(x.MeterId)
                    && x.Timestamp >= consumptionFrom
                    && x.Timestamp <= now)
                .GroupBy(x => x.MeterId)
                .Select(g => new
                {
                    MeterId = g.Key,

                    Total = g.Sum(
                        x => x.ConsumptionKwh),

                    Earliest = g.Min(
                        x => x.Timestamp),

                    Latest = g.Max(
                        x => x.Timestamp)
                })
                .ToDictionaryAsync(
                    x => x.MeterId,
                    ct);

            var frequency = await _context.MeterReadings
                .AsNoTracking()
                .Where(x =>
                    meterIds.Contains(x.MeterId)
                    && x.Timestamp > frequencyFrom
                    && x.Timestamp <= now)
                .GroupBy(x => x.MeterId)
                .Select(g => new
                {
                    MeterId = g.Key,

                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.MeterId,
                    ct);

            foreach (var meter in meters)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    if (!zoneSettings.TryGetValue(
                        meter.ZoneId,
                        out var settings))
                    {
                        _logger.LogWarning(
                            "Skipping meter {MeterId}: " +
                            "zone settings are missing.",
                            meter.Id);

                        continue;
                    }

                    if (settings.HighConsumptionThreshold
                        <= settings.LowConsumptionThreshold)
                    {
                        _logger.LogWarning(
                            "Skipping meter {MeterId}: " +
                            "invalid zone consumption thresholds.",
                            meter.Id);

                        continue;
                    }

                    consumption.TryGetValue(
                        meter.Id,
                        out var summary);

                    frequency.TryGetValue(
                        meter.Id,
                        out var readingFrequency);

                    var lastReadingAt =
                        meter.LastReadingAt;

                    if (summary is not null
                        && (
                            lastReadingAt is null
                            || summary.Latest >
                                lastReadingAt.Value
                        ))
                    {
                        lastReadingAt = summary.Latest;
                    }

                    var hasSufficientHistory =
                        summary is not null
                        && summary.Earliest <=
                            minimumHistoryDate
                        && summary.Latest >=
                            now.AddMinutes(-5);

                    var input =
                        new MeterAlertEvaluationInput(
                            meter.MeterNumber,
                            meter.IsActive,
                            meter.InstalledAt,
                            lastReadingAt,
                            now,
                            summary?.Total ?? 0m,
                            hasSufficientHistory,
                            readingFrequency?.Count ?? 0,
                            settings.HighConsumptionThreshold,
                            settings.LowConsumptionThreshold,
                            settings.AbnormalReadingFrequency,
                            settings.InactiveMeterDays);

                    var matches =
                        AlertRuleEvaluator.Evaluate(
                            input,
                            _options);

                    evaluated++;

                    violations += matches.Count;

                    foreach (var match in matches)
                    {
                        var wasCreated =
                            await PersistAlertAsync(
                                meter,
                                match,
                                now,
                                ct);

                        if (wasCreated)
                        {
                            created++;
                        }
                        else
                        {
                            updated++;
                        }
                    }
                }
                catch (OperationCanceledException)
                    when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    failed++;

                    _context.ChangeTracker.Clear();

                    _logger.LogError(
                        ex,
                        "Automatic alert evaluation failed " +
                        "for meter {MeterId}.",
                        meter.Id);
                }
            }
        }

        return new AlertEvaluationResult(
            now,
            evaluated,
            violations,
            created,
            updated,
            failed,
            false);
    }

    private async Task<bool> PersistAlertAsync(
        Meter meter,
        AlertRuleMatch match,
        DateTime now,
        CancellationToken ct)
    {
        var existing = await UpdateExistingAlertAsync(
            meter.Id,
            match,
            now,
            ct);

        if (existing > 0)
        {
            return false;
        }

        var alert = new Alert
        {
            Id = Guid.NewGuid().ToString(),

            MeterId = meter.Id,

            ZoneId = meter.ZoneId,

            RuleKey = match.RuleKey,

            Type = match.Type,

            Title = match.Title,

            Message = match.Message,

            Severity = match.Severity,

            Status = AlertStatus.Open,

            IsAutomaticallyGenerated = true,

            ObservedValue = match.ObservedValue,

            ThresholdValue = match.ThresholdValue,

            CreatedAt = now,

            LastDetectedAt = now
        };

        _context.Alerts.Add(alert);

        await AlertNotificationFactory.AddForNewAlertAsync(
             _context,
             alert,
            ct);

        try
        {
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Created automatic alert {AlertId} " +
                "for meter {MeterId}, rule {RuleKey}.",
                alert.Id,
                meter.Id,
                match.RuleKey);

            return true;
        }
        catch (DbUpdateException ex)
            when (
                ex.InnerException is PostgresException pg
                && pg.SqlState ==
                    PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName ==
                    "IX_alerts_MeterId_RuleKey")
        {
            _context.Entry(alert).State =
                EntityState.Detached;

            var affected = await UpdateExistingAlertAsync(
                meter.Id,
                match,
                now,
                ct);

            if (affected == 0)
            {
                throw;
            }

            return false;
        }
        finally
        {
            _context.Entry(alert).State =
                EntityState.Detached;
        }
    }

    private Task<int> UpdateExistingAlertAsync(
        string meterId,
        AlertRuleMatch match,
        DateTime now,
        CancellationToken ct)
    {
        return _context.Alerts
            .Where(x =>
                x.MeterId == meterId
                && x.RuleKey == match.RuleKey
                && (
                    x.Status == AlertStatus.Open
                    || x.Status ==
                        AlertStatus.Acknowledged
                ))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.LastDetectedAt,
                        (DateTime?)now)
                    .SetProperty(
                        x => x.ObservedValue,
                        (decimal?)match.ObservedValue)
                    .SetProperty(
                        x => x.ThresholdValue,
                        (decimal?)match.ThresholdValue)
                    .SetProperty(
                        x => x.Message,
                        match.Message)
                    .SetProperty(
                        x => x.Severity,
                        match.Severity),
                ct);
    }
}