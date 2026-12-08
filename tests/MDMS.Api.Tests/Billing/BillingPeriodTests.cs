
using MDMS.Api.Common.Billing;
using Xunit;

namespace MDMS.Api.Tests.Billing;

public sealed class BillingPeriodTests
{
    [Fact]
    public void Create_November_ReturnsCorrectDates()
    {
        var period = BillingPeriod.Create(2026, 11);

        Assert.Equal(
            new DateOnly(2026, 11, 1),
            period.Start);

        Assert.Equal(
            new DateOnly(2026, 11, 30),
            period.End);
    }

    [Fact]
    public void Create_LeapYear_Returns29Days()
    {
        var period = BillingPeriod.Create(2028, 2);

        Assert.Equal(
            new DateOnly(2028, 2, 29),
            period.End);
    }

    [Fact]
    public void Create_December_HandlesYearBoundary()
    {
        var period = BillingPeriod.Create(2026, 12);

        Assert.Equal(
            new DateOnly(2026, 12, 31),
            period.End);

        Assert.Equal(
            new DateTime(
                2026, 12, 31,
                18, 30, 0,
                DateTimeKind.Utc),
            period.EndExclusiveUtc);
    }

    [Fact]
    public void Create_ConvertsIstStartToUtc()
    {
        var period = BillingPeriod.Create(2026, 11);

        Assert.Equal(
            new DateTime(
                2026, 10, 31,
                18, 30, 0,
                DateTimeKind.Utc),
            period.StartUtc);
    }

    [Fact]
    public void GetLocalDate_BeforeIstMidnight()
    {
        var timestamp = new DateTime(
            2026, 10, 31,
            18, 29, 59,
            DateTimeKind.Utc);

        Assert.Equal(
            new DateOnly(2026, 10, 31),
            BillingPeriod.GetLocalDate(timestamp));
    }

    [Fact]
    public void GetLocalDate_AtIstMidnight()
    {
        var timestamp = new DateTime(
            2026, 10, 31,
            18, 30, 0,
            DateTimeKind.Utc);

        Assert.Equal(
            new DateOnly(2026, 11, 1),
            BillingPeriod.GetLocalDate(timestamp));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    [InlineData(-1)]
    public void Create_InvalidMonth_Throws(int month)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BillingPeriod.Create(2026, month));
    }
}
