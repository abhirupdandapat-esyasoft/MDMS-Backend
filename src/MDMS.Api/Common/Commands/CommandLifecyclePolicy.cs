using MDMS.Contracts.Commands;

namespace MDMS.Api.Common.Commands;

public static class CommandLifecyclePolicy
{
    public static bool IsTerminal(
        MeterCommandStatus status)
    {
        return status is
            MeterCommandStatus.Succeeded
            or MeterCommandStatus.Failed;
    }

    public static bool CanTransition(
        MeterCommandStatus current,
        MeterCommandStatus next)
    {
        return (current, next) switch
        {
            (
                MeterCommandStatus.Pending,
                MeterCommandStatus.Queued
            ) => true,

            (
                MeterCommandStatus.Pending,
                MeterCommandStatus.Processing
            ) => true,

            (
                MeterCommandStatus.Pending,
                MeterCommandStatus.Failed
            ) => true,

            (
                MeterCommandStatus.Queued,
                MeterCommandStatus.Processing
            ) => true,

            (
                MeterCommandStatus.Queued,
                MeterCommandStatus.Failed
            ) => true,

            (
                MeterCommandStatus.Processing,
                MeterCommandStatus.Queued
            ) => true,

            (
                MeterCommandStatus.Processing,
                MeterCommandStatus.Succeeded
            ) => true,

            (
                MeterCommandStatus.Processing,
                MeterCommandStatus.Failed
            ) => true,

            _ => false
        };
    }

    public static bool HasAttemptsRemaining(
        int attemptCount,
        int maxAttempts)
    {
        return maxAttempts > 0
            && attemptCount >= 0
            && attemptCount < maxAttempts;
    }

    public static bool IsLeaseExpired(
        DateTime? leaseExpiresAt,
        DateTime now)
    {
        return leaseExpiresAt.HasValue
            && leaseExpiresAt.Value <= now;
    }

    public static BulkCommandStatus GetBulkStatus(
        int total,
        int pending,
        int queued,
        int processing,
        int succeeded,
        int failed)
    {
        if (total <= 0
            || pending < 0
            || queued < 0
            || processing < 0
            || succeeded < 0
            || failed < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(total),
                "Invalid command counts.");
        }

        long count =
            (long)pending
            + queued
            + processing
            + succeeded
            + failed;

        if (count != total)
        {
            throw new ArgumentException(
                "Command counts do not match the total.");
        }

        if (succeeded == total)
        {
            return BulkCommandStatus.Succeeded;
        }

        if (failed == total)
        {
            return BulkCommandStatus.Failed;
        }

        if (succeeded + failed == total)
        {
            return BulkCommandStatus.PartiallySucceeded;
        }

        if (pending == total)
        {
            return BulkCommandStatus.Pending;
        }

        return BulkCommandStatus.Processing;
    }
}
