using System.Globalization;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Exports;
using MDMS.Api.DTOs.Reports;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class ReportService : IReportService
{
    private readonly ReadAccessScope _scope;

    public ReportService(ReadAccessScope scope)
    {
        _scope = scope;
    }

    private static string Number(decimal value)
    {
        return value.ToString(
            "0.####",
            CultureInfo.InvariantCulture);
    }

    public async Task<ConsumptionReportResult> GenerateAsync(
        ConsumptionReportRequest request,
        CancellationToken ct = default)
    {
        var actor = _scope.Actor;

        if (!actor.IsZoneAdmin ||
            string.IsNullOrWhiteSpace(actor.ZoneId))
        {
            throw new ForbiddenException(
                "Zone administrator access is required.");
        }

        if (request.From is null ||
            request.To is null)
        {
            throw new RequestValidationException(
                "Select both report dates.");
        }

        var from = request.From.Value;
        var to = request.To.Value;

        var today = DateOnly.FromDateTime(
            DateTime.UtcNow.AddMinutes(330));

        if (from > to ||
            from.Year < 1900 ||
            to > today)
        {
            throw new RequestValidationException(
                "Invalid report date range.");
        }

        if (to.DayNumber - from.DayNumber + 1 > 366)
        {
            throw new RequestValidationException(
                "Maximum report duration is 366 days.");
        }

        if (request.MeterIds is null ||
            request.MeterIds.Count > 100 ||
            request.MeterIds.Any(
                id => string.IsNullOrWhiteSpace(id)
                    || id.Length > 64))
        {
            throw new RequestValidationException(
                "Invalid meter selection.");
        }

        var ids = request.MeterIds
            .Distinct()
            .ToArray();

        var meters = _scope.Meters();

        if (ids.Length > 0)
        {
            meters = meters.Where(
                x => ids.Contains(x.Id));
        }

        var meterCount =
            await meters.CountAsync(ct);

        if (ids.Length > 0 &&
            meterCount != ids.Length)
        {
            throw new ForbiddenException(
                "One or more meters are outside your permitted zone.");
        }

        var startUtc = from
            .ToDateTime(
                TimeOnly.MinValue,
                DateTimeKind.Utc)
            .AddMinutes(-330);

        var endUtc = to
            .AddDays(1)
            .ToDateTime(
                TimeOnly.MinValue,
                DateTimeKind.Utc)
            .AddMinutes(-330);

        var readings = _scope.MeterReadings()
            .Where(x =>
                x.Timestamp >= startUtc &&
                x.Timestamp < endUtc);

        if (ids.Length > 0)
        {
            readings = readings.Where(
                x => ids.Contains(x.MeterId));
        }

        var grouped = await readings
            .GroupBy(x =>
                x.Timestamp.AddMinutes(330).Date)
            .Select(group => new
            {
                Date = group.Key,

                Units = group.Sum(
                    x => x.ConsumptionKwh),

                ReadingCount = group.Count()
            })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        var days = grouped
            .Select(x => new ReportDay(
                DateOnly.FromDateTime(x.Date),
                x.Units,
                x.ReadingCount))
            .ToList();

        return new ConsumptionReportResult(
            actor.ZoneId,
            from,
            to,
            ids,
            meterCount,
            days.Sum(x => x.Units),
            days);
    }

    public async Task<byte[]> ExportAsync(
        ConsumptionReportRequest request,
        string format,
        CancellationToken ct = default)
    {
        if (format != "csv" && format != "pdf")
        {
            throw new RequestValidationException(
                "Supported formats are CSV and PDF.");
        }

        var report = await GenerateAsync(
            request, ct);

        var selection = report.MeterIds.Length == 0
            ? "All zone meters"
            : string.Join(", ", report.MeterIds);

        if (format == "csv")
        {
            return CsvExportWriter.Write(
                [
                    "Zone ID",
                    "Meter Selection",
                    "Date",
                    "Consumption (kWh)",
                    "Reading Count"
                ],
                report.Days,
                day =>
                [
                    report.ZoneId,
                    selection,
                    day.Date.ToString("yyyy-MM-dd"),
                    Number(day.Units),
                    day.ReadingCount.ToString(
                        CultureInfo.InvariantCulture)
                ]);
        }

        return PdfTableWriter.Write(
            "Electricity Consumption Report",
            [
                $"Zone: {report.ZoneId}",

                $"Period: {report.From:yyyy-MM-dd} to {report.To:yyyy-MM-dd} (IST)",

                $"Meters: {selection}",

                $"Meter count: {report.MeterCount}",

                $"Total consumption: {Number(report.TotalConsumption)} kWh",

                $"Days with readings: {report.Days.Count}",

                "Generated at: " +
                    DateTime.UtcNow.ToString(
                        "yyyy-MM-dd HH:mm") + " UTC"
            ],
            [
                "Date",
                "Consumption (kWh)",
                "Reading Count"
            ],
            report.Days.Select(day =>
                new string?[]
                {
                    day.Date.ToString("yyyy-MM-dd"),
                    Number(day.Units),
                    day.ReadingCount.ToString(
                        CultureInfo.InvariantCulture)
                }));
    }

    public async Task<byte[]> BillPdfAsync(
        string billId,
        CancellationToken ct = default)
    {
        if (!_scope.Actor.IsCustomer)
        {
            throw new ForbiddenException(
                "Customer access is required.");
        }

        var bill = await _scope.Bills()
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.Id == billId,
                ct);

        if (bill is null)
        {
            throw new NotFoundException(
                "Bill not found.");
        }

        var days = await _scope.BillDays()
            .Where(x => x.BillId == billId)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

        return PdfTableWriter.Write(
            "Electricity Bill",
            [
                $"Bill ID: {bill.Id}",

                $"Bill number: {bill.BillNumber}",

                $"Customer: {bill.User.Name}",

                $"Meter: {bill.MeterId}",

                $"Billing period: {bill.PeriodStart:yyyy-MM-dd} to {bill.PeriodEnd:yyyy-MM-dd}",

                $"Due date: {bill.DueDate:yyyy-MM-dd}",

                $"Total consumption: {Number(bill.ConsumptionKwh)} kWh",

                $"Total amount: INR {bill.Amount.ToString("F2", CultureInfo.InvariantCulture)}",

                $"Payment status: {bill.Status}",

                $"Paid date: {bill.PaidDate?.ToString("yyyy-MM-dd") ?? "Not recorded"}"
            ],
            [
                "Date",
                "Meter Reading",
                "Consumption (kWh)",
                "Cost (INR)"
            ],
            days.Select(day =>
                new string?[]
                {
                    day.Date.ToString("yyyy-MM-dd"),
                    Number(day.Reading),
                    Number(day.ConsumptionKwh),
                    day.Cost.ToString(
                        "F2",
                        CultureInfo.InvariantCulture)
                }));
    }
}