using MDMS.Api.Common.Commands;
using MDMS.Contracts.Commands;

using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandLifecyclePolicyTests
{
    [Theory]
    [InlineData(MeterCommandStatus.Succeeded, true)]
    [InlineData(MeterCommandStatus.Failed, true)]
    [InlineData(MeterCommandStatus.Pending, false)]
    [InlineData(MeterCommandStatus.Queued, false)]
    [InlineData(MeterCommandStatus.Processing, false)]
    public void IsTerminal_ReturnsExpectedValue(
        MeterCommandStatus status,
        bool expected)
    {
        Assert.Equal(
            expected,
            CommandLifecyclePolicy.IsTerminal(status));
    }

    [Theory]
    [InlineData(
        MeterCommandStatus.Pending,
        MeterCommandStatus.Queued,
        true)]
    [InlineData(
        MeterCommandStatus.Pending,
        MeterCommandStatus.Processing,
        true)]
    [InlineData(
        MeterCommandStatus.Queued,
        MeterCommandStatus.Processing,
        true)]
    [InlineData(
        MeterCommandStatus.Processing,
        MeterCommandStatus.Succeeded,
        true)]
    [InlineData(
        MeterCommandStatus.Processing,
        MeterCommandStatus.Failed,
        true)]
    [InlineData(
        MeterCommandStatus.Processing,
        MeterCommandStatus.Queued,
        true)]
    [InlineData(
        MeterCommandStatus.Succeeded,
        MeterCommandStatus.Processing,
        false)]
    [InlineData(
        MeterCommandStatus.Failed,
        MeterCommandStatus.Queued,
        false)]
    [InlineData(
        MeterCommandStatus.Pending,
        MeterCommandStatus.Succeeded,
        false)]
    [InlineData(
        MeterCommandStatus.Processing,
        MeterCommandStatus.Pending,
        false)]
    public void CanTransition_ReturnsExpectedValue(
        MeterCommandStatus current,
        MeterCommandStatus next,
        bool expected)
    {
        Assert.Equal(
            expected,
            CommandLifecyclePolicy.CanTransition(
                current,
                next));
    }

    [Theory]
    [InlineData(0, 3, true)]
    [InlineData(1, 3, true)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, false)]
    [InlineData(4, 3, false)]
    [InlineData(-1, 3, false)]
    [InlineData(0, 0, false)]
    public void HasAttemptsRemaining_ReturnsExpectedValue(
        int attempts,
        int maximum,
        bool expected)
    {
        Assert.Equal(
            expected,
            CommandLifecyclePolicy.HasAttemptsRemaining(
                attempts,
                maximum));
    }

    [Fact]
    public void ExpiredLease_ReturnsTrue()
    {
        var now = DateTime.UtcNow;

        Assert.True(
            CommandLifecyclePolicy.IsLeaseExpired(
                now.AddSeconds(-1),
                now));
    }

    [Fact]
    public void LeaseExpiringNow_ReturnsTrue()
    {
        var now = DateTime.UtcNow;

        Assert.True(
            CommandLifecyclePolicy.IsLeaseExpired(
                now,
                now));
    }

    [Fact]
    public void ActiveLease_ReturnsFalse()
    {
        var now = DateTime.UtcNow;

        Assert.False(
            CommandLifecyclePolicy.IsLeaseExpired(
                now.AddMinutes(1),
                now));
    }

    [Fact]
    public void MissingLease_ReturnsFalse()
    {
        Assert.False(
            CommandLifecyclePolicy.IsLeaseExpired(
                null,
                DateTime.UtcNow));
    }

    [Theory]
    [InlineData(
        10, 10, 0, 0, 0, 0,
        BulkCommandStatus.Pending)]
    [InlineData(
        10, 0, 10, 0, 0, 0,
        BulkCommandStatus.Processing)]
    [InlineData(
        10, 0, 0, 10, 0, 0,
        BulkCommandStatus.Processing)]
    [InlineData(
        10, 2, 2, 1, 4, 1,
        BulkCommandStatus.Processing)]
    [InlineData(
        10, 0, 0, 0, 10, 0,
        BulkCommandStatus.Succeeded)]
    [InlineData(
        10, 0, 0, 0, 7, 3,
        BulkCommandStatus.PartiallySucceeded)]
    [InlineData(
        10, 0, 0, 0, 0, 10,
        BulkCommandStatus.Failed)]
    public void GetBulkStatus_ReturnsExpectedValue(
        int total,
        int pending,
        int queued,
        int processing,
        int succeeded,
        int failed,
        BulkCommandStatus expected)
    {
        var result =
            CommandLifecyclePolicy.GetBulkStatus(
                total,
                pending,
                queued,
                processing,
                succeeded,
                failed);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void EmptyRequest_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CommandLifecyclePolicy.GetBulkStatus(
                0, 0, 0, 0, 0, 0));
    }

    [Fact]
    public void NegativeCounts_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CommandLifecyclePolicy.GetBulkStatus(
                10, -1, 0, 0, 11, 0));
    }

    [Fact]
    public void InconsistentCounts_AreRejected()
    {
        Assert.Throws<ArgumentException>(
            () => CommandLifecyclePolicy.GetBulkStatus(
                10, 0, 0, 0, 5, 2));
    }
}
