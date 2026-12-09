using System.Globalization;
using System.Text;
using MDMS.Api.Models;

namespace MDMS.Api.Common.Commands;

public static class CommandCsvExporter
{
    public static byte[] Export(IEnumerable<MeterCommand> commands)
    {
        var builder = new StringBuilder();
        AppendRow(builder,
            "Command ID", "Request ID", "Meter ID", "Meter Number", "Command Type",
            "Status", "Attempts", "Maximum Attempts", "Created At UTC", "Started At UTC",
            "Completed At UTC", "Duration Milliseconds", "Error Code", "Error Message", "Result");

        foreach (var command in commands)
        {
            var duration = command.StartedAt.HasValue && command.CompletedAt.HasValue
                ? (double?)((command.CompletedAt.Value - command.StartedAt.Value).TotalMilliseconds)
                : null;
            AppendRow(builder,
                command.Id, command.BulkCommandRequestId, command.MeterId,
                command.Meter?.MeterNumber, command.CommandType.ToString(), command.Status.ToString(),
                command.AttemptCount.ToString(CultureInfo.InvariantCulture),
                command.MaxAttempts.ToString(CultureInfo.InvariantCulture), command.CreatedAt.ToString("O"),
                command.StartedAt?.ToString("O"), command.CompletedAt?.ToString("O"),
                duration?.ToString("F2", CultureInfo.InvariantCulture), command.ErrorCode,
                command.ErrorMessage, command.ResultJson);
        }

        var encoding = new UTF8Encoding(true);
        return encoding.GetPreamble().Concat(encoding.GetBytes(builder.ToString())).ToArray();
    }

    private static void AppendRow(StringBuilder builder, params string?[] values) =>
        builder.AppendLine(string.Join(",", values.Select(Escape)));

    public static string Escape(string? value)
    {
        value ??= string.Empty;
        var trimmed = value.TrimStart();
        if (trimmed.StartsWith("=") || trimmed.StartsWith("+") ||
            trimmed.StartsWith("-") || trimmed.StartsWith("@") ||
            value.StartsWith("\t") || value.StartsWith("\r") || value.StartsWith("\n"))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
