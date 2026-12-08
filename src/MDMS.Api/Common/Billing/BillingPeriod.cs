
namespace MDMS.Api.Common.Billing;

public sealed record BillingPeriod(
    DateOnly Start,
    DateOnly End,
    DateTime StartUtc,
    DateTime EndExclusiveUtc)
{
    public static TimeZoneInfo BillingTimeZone { get; } =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    public static DateOnly Today()
    {
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            BillingTimeZone);

        return DateOnly.FromDateTime(localNow);
    }

    public static DateOnly GetLocalDate(DateTime timestamp)
    {
        var utc = DateTime.SpecifyKind(
            timestamp,
            DateTimeKind.Utc);

        var local = TimeZoneInfo.ConvertTimeFromUtc(
            utc,
            BillingTimeZone);

        return DateOnly.FromDateTime(local);
    }

    public static BillingPeriod Create(
        int year,
        int month)
    {
        if (year < 2000 || year > 2100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(year));
        }

        if (month < 1 || month > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(month));
        }

        var start = new DateOnly(year, month, 1);

        var nextMonth = start.AddMonths(1);

        var end = nextMonth.AddDays(-1);

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(
            start.ToDateTime(TimeOnly.MinValue),
            BillingTimeZone);

        var endUtc = TimeZoneInfo.ConvertTimeToUtc(
            nextMonth.ToDateTime(TimeOnly.MinValue),
            BillingTimeZone);

        return new BillingPeriod(
            start,
            end,
            startUtc,
            endUtc);
    }
}
