using MDMS.Api.Common.Alerts;
using MDMS.Api.Enums;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class AlertLifecyclePolicyTests
{
    [Theory]
    [InlineData(AlertStatus.Open, true)]
    [InlineData(AlertStatus.Acknowledged, false)]
    [InlineData(AlertStatus.Resolved, false)]
    public void CanAcknowledge_ReturnsExpectedResult(
        AlertStatus status,
        bool expected)
    {
        Assert.Equal(
            expected,
            AlertLifecyclePolicy.CanAcknowledge(status));
    }

    [Theory]
    [InlineData(AlertStatus.Open, false)]
    [InlineData(AlertStatus.Acknowledged, true)]
    [InlineData(AlertStatus.Resolved, false)]
    public void CanResolve_ReturnsExpectedResult(
        AlertStatus status,
        bool expected)
    {
        Assert.Equal(
            expected,
            AlertLifecyclePolicy.CanResolve(status));
    }

    [Theory]
    [InlineData(AlertStatus.Open, true)]
    [InlineData(AlertStatus.Acknowledged, true)]
    [InlineData(AlertStatus.Resolved, false)]
    public void IsUnresolved_ReturnsExpectedResult(
        AlertStatus status,
        bool expected)
    {
        Assert.Equal(
            expected,
            AlertLifecyclePolicy.IsUnresolved(status));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Meter repaired.", true)]
    public void ResolutionNote_IsValidated(
        string? note,
        bool expected)
    {
        Assert.Equal(
            expected,
            AlertLifecyclePolicy
                .IsValidResolutionNote(note));
    }

    [Fact]
    public void NoteWith2000Characters_IsAllowed()
    {
        var note = new string('a', 2000);

        Assert.True(
            AlertLifecyclePolicy
                .IsValidResolutionNote(note));
    }

    [Fact]
    public void NoteWith2001Characters_IsRejected()
    {
        var note = new string('a', 2001);

        Assert.False(
            AlertLifecyclePolicy
                .IsValidResolutionNote(note));
    }
}