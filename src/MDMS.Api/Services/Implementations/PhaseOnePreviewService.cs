using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class PhaseOnePreviewService(IUnitOfWork unitOfWork, ReadAccessScope scope, IReadService reads)
{
    public async Task<object> ReadAsync(
        string resource, string? id, IQueryCollection query, CancellationToken ct)
    {
        if (resource == "userStatus" && scope.Actor.IsEnterpriseAdmin
            && int.TryParse(query["year"], out var year) && year is >= 2 and < 9999)
        {
            var cutoff = new DateTime(year + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var states = await unitOfWork.GetRepository<UserStatusHistory>().Query()
                .Where(entry => entry.ChangedAt < cutoff)
                .GroupBy(entry => entry.UserId)
                .Select(group => group.OrderByDescending(entry => entry.ChangedAt)
                    .ThenByDescending(entry => entry.Id).Select(entry => entry.IsActive).First())
                .ToListAsync(ct);
            return new PreviewUserStatusDto(states.Count(active => active), states.Count(active => !active));
        }

        if (resource is "readings" or "dailyUsage")
        {
            if (id is not null
                || !DateOnly.TryParseExact(query["from"], "yyyy-MM-dd", out var from)
                || !DateOnly.TryParseExact(query["through"], "yyyy-MM-dd", out var through)
                || from > through || through.DayNumber - from.DayNumber > 731)
            {
                throw new RequestValidationException("Provide a valid reading date range of up to 732 days.");
            }

            var meterId = query["meterId"].ToString();
            var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddMinutes(-330);
            var end = through.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc).AddMinutes(-330);
            var rows = scope.MeterReadings()
                .Where(row => row.Timestamp >= start && row.Timestamp <= end);
            if (!string.IsNullOrEmpty(meterId))
                rows = rows.Where(row => row.MeterId == meterId);

            if (resource == "dailyUsage")
            {
                return await rows.GroupBy(row => new { Date = row.Timestamp.AddMinutes(330).Date, row.Meter.ZoneId })
                    .OrderBy(group => group.Key.Date)
                    .Select(group => new PreviewDailyUsageDto(group.Key.Date, group.Key.ZoneId,
                        group.Sum(row => row.ConsumptionKwh), group.Count()))
                    .ToListAsync(ct);
            }

            if (string.IsNullOrEmpty(meterId))
                throw new RequestValidationException("Provide a meter ID.");

            return await rows
                .OrderBy(row => row.Timestamp)
                .Select(row => new PreviewReadingDto(row.Timestamp.AddMinutes(330), row.ConsumptionKwh, row.CumulativeReading))
                .ToListAsync(ct);
        }

        return await reads.ReadAsync(resource, query, id, ct);
    }

    public sealed record PreviewUserStatusDto(int Active, int Deactivated);
    public sealed record PreviewDailyUsageDto(DateTime Date, string ZoneId, decimal Usage, int Count);
    public sealed record PreviewReadingDto(DateTime Timestamp, decimal Consumption, decimal? Reading);
}
