using MDMS.Api.Common.Commands;
using MDMS.Contracts.Commands;

using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class BulkCommandPolicyTests
{
    [Fact]
    public void DuplicateMeters_AreRemoved()
    {
        var result =
            BulkCommandPolicy.NormalizeMeterIds(
                ["meter-1", "meter-1", "meter-2"]);

        Assert.Equal(2, result.Length);
    }

    [Fact]
    public void MeterIds_AreSorted()
    {
        var result =
            BulkCommandPolicy.NormalizeMeterIds(
                ["meter-3", "meter-1", "meter-2"]);

        Assert.Equal(
            new[] { "meter-1", "meter-2", "meter-3" },
            result);
    }

    [Fact]
    public void EmptyMeterList_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => BulkCommandPolicy.NormalizeMeterIds(
                Array.Empty<string>()));
    }

    [Fact]
    public void EmptyMeterId_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => BulkCommandPolicy.NormalizeMeterIds(
                ["meter-1", ""]));
    }

    [Fact]
    public void MoreThan500Meters_IsRejected()
    {
        var ids = Enumerable.Range(1, 501)
            .Select(x => $"meter-{x}");

        Assert.Throws<ArgumentException>(
            () => BulkCommandPolicy.NormalizeMeterIds(ids));
    }

    [Fact]
    public void MissingIdempotencyKey_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => BulkCommandPolicy
                .NormalizeIdempotencyKey(null));
    }

    [Fact]
    public void LongIdempotencyKey_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => BulkCommandPolicy
                .NormalizeIdempotencyKey(
                    new string('a', 101)));
    }

    [Fact]
    public void IdempotencyKey_IsTrimmed()
    {
        Assert.Equal(
            "request-1",
            BulkCommandPolicy.NormalizeIdempotencyKey(
                " request-1 "));
    }

    [Fact]
    public void DifferentMeterOrder_HasSameFingerprint()
    {
        var first =
            BulkCommandPolicy.CreateFingerprint(
                MeterCommandType.PingMeter,
                ["meter-1", "meter-2"]);

        var second =
            BulkCommandPolicy.CreateFingerprint(
                MeterCommandType.PingMeter,
                ["meter-2", "meter-1"]);

        Assert.Equal(first, second);
    }

    [Fact]
    public void DifferentCommands_HaveDifferentFingerprints()
    {
        var first =
            BulkCommandPolicy.CreateFingerprint(
                MeterCommandType.PingMeter,
                ["meter-1"]);

        var second =
            BulkCommandPolicy.CreateFingerprint(
                MeterCommandType.RequestLatestReading,
                ["meter-1"]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void DifferentMeters_HaveDifferentFingerprints()
    {
        var first =
            BulkCommandPolicy.CreateFingerprint(
                MeterCommandType.PingMeter,
                ["meter-1"]);

        var second =
            BulkCommandPolicy.CreateFingerprint(
                MeterCommandType.PingMeter,
                ["meter-2"]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void InvalidCommandType_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => BulkCommandPolicy.CreateFingerprint(
                (MeterCommandType)999,
                ["meter-1"]));
    }
}
