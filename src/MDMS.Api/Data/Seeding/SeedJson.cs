using System.Globalization;
using System.Text.Json;

namespace MDMS.Api.Data.Seeding;

internal static class SeedJson
{
    private static readonly TimeSpan IndiaOffset =
        TimeSpan.FromMinutes(330);

    public static string Text(
        this JsonElement item,
        string property)
    {
        return item.GetProperty(property).GetString()
            ?? throw new InvalidDataException(
                $"Missing value: {property}");
    }

    public static string? OptionalText(
        this JsonElement item,
        string property)
    {
        if (!item.TryGetProperty(property, out var value))
            return null;

        return value.ValueKind == JsonValueKind.Null
            ? null
            : value.GetString();
    }

    public static int Int(
        this JsonElement item,
        string property)
    {
        return item.GetProperty(property).GetInt32();
    }

    public static decimal Number(
        this JsonElement item,
        string property)
    {
        return item.GetProperty(property).GetDecimal();
    }

    public static bool Bool(
        this JsonElement item,
        string property)
    {
        return item.GetProperty(property).GetBoolean();
    }

    public static DateOnly Date(
        this JsonElement item,
        string property)
    {
        return DateOnly.ParseExact(
            item.Text(property),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture);
    }

    public static DateOnly? OptionalDate(
        this JsonElement item,
        string property)
    {
        var value = item.OptionalText(property);

        return value is null
            ? null
            : DateOnly.ParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);
    }

    public static DateTime Utc(
        this JsonElement item,
        string property)
    {
        return DateTimeOffset.Parse(
            item.Text(property),
            CultureInfo.InvariantCulture
        ).UtcDateTime;
    }

    public static DateTime LocalMidnightUtc(DateOnly date)
    {
        var localTime = date.ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(
            localTime,
            IndiaOffset
        ).UtcDateTime;
    }

    public static DateOnly IndiaToday(DateTime utcNow)
    {
        var localTime = new DateTimeOffset(utcNow)
            .ToOffset(IndiaOffset);

        return DateOnly.FromDateTime(localTime.DateTime);
    }

    public static JsonElement[] Rows(
        this JsonElement root,
        string collection)
    {
        return root.GetProperty(collection)
            .EnumerateArray()
            .ToArray();
    }

    public static bool Active(this JsonElement item)
    {
        return item.Text("status") switch
        {
            "Active" => true,
            "Deactivated" => false,
            var status => throw new InvalidDataException(
                $"Unknown status: {status}")
        };
    }
}