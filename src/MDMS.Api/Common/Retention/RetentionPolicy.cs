namespace MDMS.Api.Common.Retention;

public static class RetentionPolicy
{
    public static DateTime GetCutoff(
        DateTime utcNow,
        int retentionMonths)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Retention requires a UTC timestamp.",
                nameof(utcNow));
        }

        if (retentionMonths is < 1 or > 1200)
        {
            throw new ArgumentOutOfRangeException(
                nameof(retentionMonths));
        }

        return utcNow.AddMonths(
            -retentionMonths);
    }
}