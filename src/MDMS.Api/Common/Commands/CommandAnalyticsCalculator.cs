using MDMS.Api.DTOs.Commands;
using MDMS.Api.Models;
using MDMS.Contracts.Commands;

namespace MDMS.Api.Common.Commands;

public static class CommandAnalyticsCalculator
{
    public static CommandAnalyticsDto Calculate(
        string requestId,
        IReadOnlyCollection<MeterCommand> commands)
    {
        var total = commands.Count;
        var pending = commands.Count(x => x.Status == MeterCommandStatus.Pending);
        var queued = commands.Count(x => x.Status == MeterCommandStatus.Queued);
        var processing = commands.Count(x => x.Status == MeterCommandStatus.Processing);
        var succeeded = commands.Count(x => x.Status == MeterCommandStatus.Succeeded);
        var failed = commands.Count(x => x.Status == MeterCommandStatus.Failed);
        var completed = succeeded + failed;
        var durations = commands
            .Where(x => x.StartedAt.HasValue && x.CompletedAt.HasValue &&
                x.CompletedAt.Value >= x.StartedAt.Value)
            .Select(x => (x.CompletedAt!.Value - x.StartedAt!.Value).TotalMilliseconds)
            .ToArray();

        return new CommandAnalyticsDto(
            requestId, total, pending, queued, processing, succeeded, failed,
            completed, commands.Sum(x => x.AttemptCount),
            commands.Count(x => x.AttemptCount > 1),
            Percentage(succeeded, completed), Percentage(failed, completed),
            Percentage(completed, total),
            durations.Length == 0 ? 0 : Math.Round(durations.Average(), 2),
            durations.Length == 0 ? 0 : Math.Round(durations.Max(), 2),
            commands.Where(x => x.StartedAt.HasValue).Min(x => x.StartedAt),
            commands.Where(x => x.CompletedAt.HasValue).Max(x => x.CompletedAt));
    }

    public static decimal Percentage(int numerator, int denominator) =>
        denominator <= 0 ? 0 : Math.Round(numerator * 100m / denominator, 2);
}
