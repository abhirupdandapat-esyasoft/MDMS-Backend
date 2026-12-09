using Npgsql;

namespace MDMS.Worker.Services;

public static class CommandRetryPolicy
{
    public static bool CanRetry(
        int attemptCount,
        int maxAttempts)
    {
        return attemptCount < maxAttempts;
    }

    public static bool IsTransient(Exception exception)
    {
        if (exception is TimeoutException)
        {
            return true;
        }

        if (exception is NpgsqlException npgsql
            && npgsql.IsTransient)
        {
            return true;
        }

        return exception.InnerException is not null
            && IsTransient(exception.InnerException);
    }

    public static TimeSpan GetDelay(
        int attemptCount,
        int baseDelaySeconds)
    {
        var exponent = Math.Clamp(
            attemptCount - 1,
            0,
            5);

        var seconds = Math.Min(
            baseDelaySeconds * Math.Pow(2, exponent),
            60);

        return TimeSpan.FromSeconds(seconds);
    }

    public static bool HasActiveLease(
        DateTime? leaseExpiresAt,
        DateTime now)
    {
        return leaseExpiresAt.HasValue
            && leaseExpiresAt.Value > now;
    }
}
