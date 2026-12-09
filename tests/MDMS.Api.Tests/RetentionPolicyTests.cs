using MDMS.Api.Common.Retention;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class RetentionPolicyTests
{
    [Theory]
    [InlineData(1, 2026, 11, 9)]
    [InlineData(12, 2025, 12, 9)]
    [InlineData(24, 2024, 12, 9)]
    [InlineData(36, 2023, 12, 9)]
    public void GetCutoff_SubtractsCalendarMonths(
        int months,
        int year,
        int month,
        int day)
    {
        var now = new DateTime(
            2026, 12, 9,
            10, 30, 0,
            DateTimeKind.Utc);

        var expected = new DateTime(
            year, month, day,
            10, 30, 0,
            DateTimeKind.Utc);

        Assert.Equal(
            expected,
            RetentionPolicy.GetCutoff(
                now,
                months));
    }

    [Fact]
    public void GetCutoff_HandlesMonthEnd()
    {
        var now = new DateTime(
            2026, 3, 31,
            0, 0, 0,
            DateTimeKind.Utc);

        var expected = new DateTime(
            2026, 2, 28,
            0, 0, 0,
            DateTimeKind.Utc);

        Assert.Equal(
            expected,
            RetentionPolicy.GetCutoff(
                now,
                1));
    }

    [Fact]
    public void GetCutoff_HandlesLeapYear()
    {
        var now = new DateTime(
            2024, 3, 31,
            0, 0, 0,
            DateTimeKind.Utc);

        var expected = new DateTime(
            2024, 2, 29,
            0, 0, 0,
            DateTimeKind.Utc);

        Assert.Equal(
            expected,
            RetentionPolicy.GetCutoff(
                now,
                1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1201)]
    public void GetCutoff_RejectsInvalidMonths(
        int months)
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () => RetentionPolicy.GetCutoff(
                DateTime.UtcNow,
                months));
    }

    [Fact]
    public void GetCutoff_RequiresUtc()
    {
        var local = new DateTime(
            2026, 12, 9,
            0, 0, 0,
            DateTimeKind.Local);

        Assert.Throws<ArgumentException>(
            () => RetentionPolicy.GetCutoff(
                local,
                12));
    }
}