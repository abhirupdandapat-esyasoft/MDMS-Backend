using System.Text;
using System.Text.Json;

using MDMS.Contracts.Commands;

using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandMessageSerializerTests
{
    private static MeterCommandMessage CreateMessage()
    {
        return new MeterCommandMessage(
            MessageId: "message-001",

            CommandId: "command-001",

            BulkRequestId: "request-001",

            MeterId: "meter-001",

            CommandType: MeterCommandType.PingMeter,

            CreatedAt: new DateTime(
                2026, 12, 9,
                12, 30, 0,
                DateTimeKind.Utc));
    }

    [Fact]
    public void Serialize_UsesCamelCaseProperties()
    {
        var json =
            CommandMessageSerializer.Serialize(
                CreateMessage());

        using var document =
            JsonDocument.Parse(json);

        Assert.Equal(
            "message-001",
            document.RootElement
                .GetProperty("messageId")
                .GetString());

        Assert.Equal(
            "command-001",
            document.RootElement
                .GetProperty("commandId")
                .GetString());
    }

    [Fact]
    public void Serialize_UsesStringCommandType()
    {
        var json =
            CommandMessageSerializer.Serialize(
                CreateMessage());

        using var document =
            JsonDocument.Parse(json);

        Assert.Equal(
            "PingMeter",
            document.RootElement
                .GetProperty("commandType")
                .GetString());
    }

    [Fact]
    public void SerializeAndDeserialize_ReturnsSameMessage()
    {
        var original = CreateMessage();

        var json =
            CommandMessageSerializer.Serialize(
                original);

        var decoded =
            CommandMessageSerializer.Deserialize(
                json);

        Assert.Equal(original, decoded);
    }

    [Fact]
    public void Utf8Serialization_ReturnsSameMessage()
    {
        var original = CreateMessage();

        var bytes =
            CommandMessageSerializer
                .SerializeToUtf8Bytes(original);

        var decoded =
            CommandMessageSerializer.Deserialize(
                bytes);

        Assert.Equal(original, decoded);
    }

    [Fact]
    public void UnsupportedSchemaVersion_IsRejected()
    {
        var message = CreateMessage() with
        {
            SchemaVersion = 99
        };

        Assert.Throws<ArgumentException>(
            () => CommandMessageSerializer.Serialize(
                message));
    }

    [Fact]
    public void EmptyCommandId_IsRejected()
    {
        var message = CreateMessage() with
        {
            CommandId = string.Empty
        };

        Assert.Throws<ArgumentException>(
            () => CommandMessageSerializer.Serialize(
                message));
    }

    [Fact]
    public void EmptyMessageId_IsRejected()
    {
        var message = CreateMessage() with
        {
            MessageId = string.Empty
        };

        Assert.Throws<ArgumentException>(
            () => CommandMessageSerializer.Serialize(
                message));
    }

    [Fact]
    public void InvalidCommandType_IsRejected()
    {
        var message = CreateMessage() with
        {
            CommandType = (MeterCommandType)999
        };

        Assert.Throws<ArgumentException>(
            () => CommandMessageSerializer.Serialize(
                message));
    }

    [Fact]
    public void NonUtcTimestamp_IsRejected()
    {
        var message = CreateMessage() with
        {
            CreatedAt = DateTime.SpecifyKind(
                DateTime.UtcNow,
                DateTimeKind.Unspecified)
        };

        Assert.Throws<ArgumentException>(
            () => CommandMessageSerializer.Serialize(
                message));
    }

    [Fact]
    public void InvalidJson_IsRejected()
    {
        Assert.Throws<JsonException>(
            () => CommandMessageSerializer.Deserialize(
                "invalid-json"));
    }

    [Fact]
    public void NumericCommandType_IsRejected()
    {
        var json =
            CommandMessageSerializer.Serialize(
                CreateMessage());

        json = json.Replace(
            "\"PingMeter\"",
            "1");

        Assert.Throws<JsonException>(
            () => CommandMessageSerializer.Deserialize(
                json));
    }

    [Fact]
    public void NullMessage_IsRejected()
    {
        Assert.Throws<JsonException>(
            () => CommandMessageSerializer.Deserialize(
                "null"));
    }

    [Fact]
    public void LatestReadingCommand_RoundTrips()
    {
        var original = CreateMessage() with
        {
            CommandType =
                MeterCommandType.RequestLatestReading
        };

        var json =
            CommandMessageSerializer.Serialize(
                original);

        var decoded =
            CommandMessageSerializer.Deserialize(
                json);

        Assert.Equal(original, decoded);
    }

    [Fact]
    public void Utf8Payload_ContainsSchemaVersion()
    {
        var bytes =
            CommandMessageSerializer
                .SerializeToUtf8Bytes(
                    CreateMessage());

        var json =
            Encoding.UTF8.GetString(bytes);

        using var document =
            JsonDocument.Parse(json);

        Assert.Equal(
            1,
            document.RootElement
                .GetProperty("schemaVersion")
                .GetInt32());
    }
}
