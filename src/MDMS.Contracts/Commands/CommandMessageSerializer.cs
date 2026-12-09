using System.Text.Json;
using System.Text.Json.Serialization;

namespace MDMS.Contracts.Commands;

public static class CommandMessageSerializer
{
    private static readonly JsonSerializerOptions Options =
        CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,

            PropertyNameCaseInsensitive = true
        };

        options.Converters.Add(
            new JsonStringEnumConverter(
                namingPolicy: null,
                allowIntegerValues: false));

        return options;
    }

    public static string Serialize(
        MeterCommandMessage message)
    {
        Validate(message);

        return JsonSerializer.Serialize(
            message,
            Options);
    }

    public static byte[] SerializeToUtf8Bytes(
        MeterCommandMessage message)
    {
        Validate(message);

        return JsonSerializer.SerializeToUtf8Bytes(
            message,
            Options);
    }

    public static MeterCommandMessage Deserialize(
        ReadOnlySpan<byte> payload)
    {
        var message =
            JsonSerializer.Deserialize<MeterCommandMessage>(
                payload,
                Options);

        if (message is null)
        {
            throw new JsonException(
                "Command message cannot be null.");
        }

        Validate(message);

        return message;
    }

    public static MeterCommandMessage Deserialize(
        string payload)
    {
        var message =
            JsonSerializer.Deserialize<MeterCommandMessage>(
                payload,
                Options);

        if (message is null)
        {
            throw new JsonException(
                "Command message cannot be null.");
        }

        Validate(message);

        return message;
    }

    private static void Validate(
        MeterCommandMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (string.IsNullOrWhiteSpace(message.MessageId)
            || string.IsNullOrWhiteSpace(message.CommandId)
            || string.IsNullOrWhiteSpace(message.BulkRequestId)
            || string.IsNullOrWhiteSpace(message.MeterId))
        {
            throw new ArgumentException(
                "Command message identifiers are required.");
        }

        if (!Enum.IsDefined(message.CommandType))
        {
            throw new ArgumentException(
                "Unsupported meter command type.");
        }

        if (message.SchemaVersion !=
            CommandMessagingConstants.CurrentSchemaVersion)
        {
            throw new ArgumentException(
                "Unsupported command message schema version.");
        }

        if (message.CreatedAt == default
            || message.CreatedAt.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Command creation timestamp must be UTC.");
        }
    }
}
