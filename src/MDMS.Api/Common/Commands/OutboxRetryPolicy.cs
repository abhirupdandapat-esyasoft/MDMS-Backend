namespace MDMS.Api.Common.Commands;

public static class OutboxRetryPolicy
{
    public static TimeSpan GetDelay(
        int attemptCount,
        int initialSeconds,
        int maximumSeconds)
    {
        var exponent = Math.Clamp(
            attemptCount - 1,
            0,
            20);

        var seconds = Math.Min(
            maximumSeconds,
            initialSeconds * Math.Pow(2, exponent));

        return TimeSpan.FromSeconds(seconds);
    }
}
