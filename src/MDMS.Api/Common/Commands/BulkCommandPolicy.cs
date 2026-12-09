using System.Security.Cryptography;
using System.Text.Json;

using MDMS.Contracts.Commands;

namespace MDMS.Api.Common.Commands;

public static class BulkCommandPolicy
{
    public const int MaximumMeters = 500;

    public static string[] NormalizeMeterIds(
        IEnumerable<string> meterIds)
    {
        ArgumentNullException.ThrowIfNull(meterIds);

        var ids = meterIds.ToArray();

        if (ids.Length == 0)
        {
            throw new ArgumentException(
                "At least one meter is required.");
        }

        if (ids.Length > MaximumMeters)
        {
            throw new ArgumentException(
                $"Maximum {MaximumMeters} meters are allowed.");
        }

        if (ids.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Meter identifiers cannot be empty.");
        }

        return ids
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
    }

    public static string NormalizeIdempotencyKey(
        string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException(
                "Idempotency-Key header is required.");
        }

        key = key.Trim();

        if (key.Length > 100)
        {
            throw new ArgumentException(
                "Idempotency key cannot exceed 100 characters.");
        }

        if (key.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Invalid idempotency key.");
        }

        return key;
    }

    public static string CreateFingerprint(
        MeterCommandType commandType,
        IEnumerable<string> meterIds)
    {
        if (!Enum.IsDefined(commandType))
        {
            throw new ArgumentException(
                "Unsupported command type.");
        }

        var ids = NormalizeMeterIds(meterIds);

        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new
            {
                CommandType = commandType.ToString(),
                MeterIds = ids
            });

        return Convert.ToHexString(
            SHA256.HashData(payload));
    }
}
