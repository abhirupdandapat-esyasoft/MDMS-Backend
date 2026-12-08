
using System.Globalization;
using System.Text.Json;

using MDMS.Api.Common.Billing;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace MDMS.Api.Services.Implementations;

public sealed class BillGenerationService
    : IBillGenerationService
{
    private readonly ApplicationDbContext _context;
    private readonly ITariffService _tariffService;
    private readonly ILogger<BillGenerationService> _logger;

    public BillGenerationService(
        ApplicationDbContext context,
        ITariffService tariffService,
        ILogger<BillGenerationService> logger)
    {
        _context = context;
        _tariffService = tariffService;
        _logger = logger;
    }

    public async Task<BillGenerationResultDto> GenerateAsync(
        int year,
        int month,
        string? actorId,
        CancellationToken ct = default)
    {
        var period = BillingPeriod.Create(
            year,
            month);

        if (period.End >= BillingPeriod.Today())
        {
            throw new ArgumentException(
                "Only completed billing months can be generated.");
        }

        var meters = await _context.Meters
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                x.InstalledAt < period.EndExclusiveUtc)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.MeterNumber
            })
            .ToListAsync(ct);

        var results =
            new List<BillGenerationItemDto>();

        foreach (var meter in meters)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var result = await GenerateForMeterAsync(
                    meter.Id,
                    period,
                    actorId,
                    ct);

                results.Add(result);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();

                _logger.LogError(
                    ex,
                    "Bill generation failed for meter {MeterId}",
                    meter.Id);

                results.Add(
                    new BillGenerationItemDto(
                        meter.Id,
                        meter.MeterNumber,
                        "Failed",
                        null,
                        null,
                        "Bill generation failed. Check server logs."));
            }
        }

        return new BillGenerationResultDto(
            period.Start,
            period.End,
            meters.Count,
            results.Count(x => x.Status == "Generated"),
            results.Count(x => x.Status == "Skipped"),
            results.Count(x => x.Status == "Failed"),
            results
                .Where(x => x.Status == "Generated")
                .Sum(x => x.Amount ?? 0m),
            results.AsReadOnly());
    }

    private async Task<BillGenerationItemDto>
        GenerateForMeterAsync(
            string meterId,
            BillingPeriod period,
            string? actorId,
            CancellationToken ct)
    {
        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        try
        {
            var meter = await _context.Meters
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM "meters"
                    WHERE "Id" = {meterId}
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .SingleAsync(ct);

            if (!meter.IsActive)
            {
                await transaction.CommitAsync(ct);

                return new BillGenerationItemDto(
                    meter.Id,
                    meter.MeterNumber,
                    "Skipped",
                    null,
                    null,
                    "Meter is inactive.");
            }

            var existingBill = await _context.Bills
                .AsNoTracking()
                .Where(x =>
                    x.MeterId == meter.Id &&
                    x.PeriodStart == period.Start &&
                    x.PeriodEnd == period.End)
                .Select(x => new
                {
                    x.Id,
                    x.Amount
                })
                .FirstOrDefaultAsync(ct);

            if (existingBill is not null)
            {
                await transaction.CommitAsync(ct);

                return new BillGenerationItemDto(
                    meter.Id,
                    meter.MeterNumber,
                    "Skipped",
                    existingBill.Id,
                    existingBill.Amount,
                    "Bill already exists.");
            }

            var readings = await _context.MeterReadings
                .AsNoTracking()
                .Where(x =>
                    x.MeterId == meter.Id &&
                    x.Timestamp >= period.StartUtc &&
                    x.Timestamp < period.EndExclusiveUtc)
                .OrderBy(x => x.Timestamp)
                .ThenBy(x => x.Id)
                .Select(x => new
                {
                    x.Timestamp,
                    x.ConsumptionKwh,
                    x.CumulativeReading
                })
                .ToListAsync(ct);

            if (readings.Count == 0)
            {
                await transaction.CommitAsync(ct);

                return new BillGenerationItemDto(
                    meter.Id,
                    meter.MeterNumber,
                    "Failed",
                    null,
                    null,
                    "No readings exist for the billing period.");
            }

            if (readings.Any(x => x.ConsumptionKwh < 0m))
            {
                await transaction.CommitAsync(ct);

                return new BillGenerationItemDto(
                    meter.Id,
                    meter.MeterNumber,
                    "Failed",
                    null,
                    null,
                    "Negative consumption readings detected.");
            }

            var dailyGroups = readings
                .GroupBy(x =>
                    BillingPeriod.GetLocalDate(
                        x.Timestamp))
                .ToDictionary(
                    group => group.Key,
                    group => new
                    {
                        Consumption = group.Sum(
                            x => x.ConsumptionKwh),

                        LastReading = group
                            .LastOrDefault(
                                x => x.CumulativeReading.HasValue)
                            ?.CumulativeReading
                    });

            var days = new List<DailyConsumptionInput>();

            var missingDays = new List<DateOnly>();

            var previousReading = await _context.MeterReadings
                .AsNoTracking()
                .Where(x =>
                    x.MeterId == meter.Id &&
                    x.Timestamp < period.StartUtc &&
                    x.CumulativeReading.HasValue)
                .OrderByDescending(x => x.Timestamp)
                .ThenByDescending(x => x.Id)
                .Select(x => x.CumulativeReading)
                .FirstOrDefaultAsync(ct);

            var runningReading = previousReading ?? 0m;

            for (var date = period.Start;
                 date <= period.End;
                 date = date.AddDays(1))
            {
                if (!dailyGroups.TryGetValue(
                    date,
                    out var group))
                {
                    missingDays.Add(date);
                    continue;
                }

                runningReading = group.LastReading
                    ?? runningReading + group.Consumption;

                days.Add(
                    new DailyConsumptionInput(
                        date,
                        runningReading,
                        group.Consumption));
            }

            if (missingDays.Count > 0)
            {
                await transaction.CommitAsync(ct);

                var missing = string.Join(
                    ", ",
                    missingDays.Select(
                        x => x.ToString("yyyy-MM-dd")));

                return new BillGenerationItemDto(
                    meter.Id,
                    meter.MeterNumber,
                    "Failed",
                    null,
                    null,
                    $"Missing reading dates: {missing}");
            }

            var dueDate = _tariffService
                .CalculateDueDate(period.End);

            var isOverdue = _tariffService
                .ShouldApplyLateFee(
                    dueDate,
                    BillingPeriod.Today(),
                    false);

            var calculation = _tariffService
                .CalculateMonthly(days, isOverdue);

            var breakdown = calculation.Breakdown;

            var now = DateTime.UtcNow;

            var bill = new Bill
            {
                BillNumber = CreateBillNumber(period),

                UserId = meter.OwnerId,
                MeterId = meter.Id,
                ZoneId = meter.ZoneId,

                PeriodStart = period.Start,
                PeriodEnd = period.End,
                DueDate = dueDate,

                ConsumptionKwh =
                    breakdown.ConsumptionKwh,

                EnergyCharge =
                    breakdown.EnergyCharge,

                FixedCharge =
                    breakdown.FixedCharge,

                TaxAmount =
                    breakdown.TaxAmount,

                LateFee =
                    breakdown.LateFee,

                Amount =
                    breakdown.TotalAmount,

                TariffVersion =
                    breakdown.TariffVersion,

                Status = isOverdue
                    ? BillStatus.Overdue
                    : BillStatus.Pending,

                CreatedAt = now,
                GeneratedAt = now,

                LateFeeAppliedAt = isOverdue
                    ? now
                    : null
            };

            foreach (var day in calculation.Days)
            {
                bill.BillDays.Add(
                    new BillDay
                    {
                        BillId = bill.Id,

                        Date = day.Date,

                        Reading = day.Reading,

                        ConsumptionKwh =
                            day.ConsumptionKwh,

                        EnergyCharge =
                            day.EnergyCharge,

                        FixedCharge =
                            day.FixedCharge,

                        TaxAmount =
                            day.TaxAmount,

                        LateFee =
                            day.LateFee,

                        Cost = day.Cost,

                        Notes =
                            dailyGroups[day.Date]
                                .LastReading.HasValue
                            ? "Actual meter readings"
                            : "Cumulative reading reconstructed"
                    });
            }

            _context.Bills.Add(bill);

            _context.Notifications.Add(
                new Notification
                {
                    UserId = meter.OwnerId,

                    Title = "New electricity bill",

                    Message =
                        $"Your electricity bill for " +
                        $"{period.Start.ToString("MMMM yyyy", CultureInfo.InvariantCulture)} " +
                        $"is INR {bill.Amount:F2}. " +
                        $"Due date: {bill.DueDate:dd MMM yyyy}.",

                    Type = NotificationType.BillGenerated,

                    ReferenceId = bill.Id,

                    IsRead = false,

                    CreatedAt = now
                });

            _context.AuditLogs.Add(
                new AuditLog
                {
                    ActorId = actorId,

                    ZoneId = meter.ZoneId,

                    Action = "Generate",

                    ResourceType = "Bill",

                    ResourceId = bill.Id,

                    Description =
                        $"Generated bill {bill.BillNumber} " +
                        $"for meter {meter.MeterNumber}.",

                    Result = "Success",

                    NewValues = JsonSerializer.Serialize(
                        new
                        {
                            bill.BillNumber,
                            bill.MeterId,
                            bill.PeriodStart,
                            bill.PeriodEnd,
                            bill.ConsumptionKwh,
                            bill.Amount,
                            bill.Status,
                            bill.TariffVersion
                        }),

                    CreatedAt = now
                });

            await _context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            _context.ChangeTracker.Clear();

            return new BillGenerationItemDto(
                meter.Id,
                meter.MeterNumber,
                "Generated",
                bill.Id,
                bill.Amount,
                null);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            await transaction.RollbackAsync(ct);

            _context.ChangeTracker.Clear();

            var existing = await _context.Bills
                .AsNoTracking()
                .Where(x =>
                    x.MeterId == meterId &&
                    x.PeriodStart == period.Start &&
                    x.PeriodEnd == period.End)
                .Select(x => new
                {
                    x.Id,
                    x.Amount,
                    x.Meter.MeterNumber
                })
                .FirstOrDefaultAsync(ct);

            if (existing is null)
            {
                throw;
            }

            return new BillGenerationItemDto(
                meterId,
                existing.MeterNumber,
                "Skipped",
                existing.Id,
                existing.Amount,
                "Bill already generated by another request.");
        }
        catch
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            _context.ChangeTracker.Clear();

            throw;
        }
    }

    private static string CreateBillNumber(
        BillingPeriod period)
    {
        return $"MDMS-{period.Start:yyyyMM}-" +
               Guid.NewGuid()
                   .ToString("N")
                   .ToUpperInvariant();
    }
}
