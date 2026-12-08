
using MDMS.Api.Common.Billing;
using Xunit;

namespace MDMS.Api.Tests.Billing;

public sealed class BillingMoneyTests
{
    [Fact]
    public void Round_HalfPaise_RoundsAwayFromZero()
    {
        Assert.Equal(
            100.13m,
            BillingMoney.Round(100.125m));
    }

    [Fact]
    public void ToPaise_OfficialBill_ReturnsCorrectAmount()
    {
        Assert.Equal(
            127680L,
            BillingMoney.ToPaise(1276.80m));
    }

    [Fact]
    public void FromPaise_OfficialBill_ReturnsCorrectAmount()
    {
        Assert.Equal(
            1276.80m,
            BillingMoney.FromPaise(127680));
    }

    [Fact]
    public void ToPaise_ZeroAmount_ReturnsZero()
    {
        Assert.Equal(
            0L,
            BillingMoney.ToPaise(0m));
    }

    [Fact]
    public void ToPaise_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BillingMoney.ToPaise(-1m));
    }

    [Fact]
    public void ToPaise_FractionOfPaise_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => BillingMoney.ToPaise(100.123m));
    }

    [Fact]
    public void FromPaise_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BillingMoney.FromPaise(-1));
    }

    [Fact]
    public void MoneyConversion_RoundTrip_PreservesAmount()
    {
        const decimal amount = 1301.80m;

        var paise = BillingMoney.ToPaise(amount);

        var result = BillingMoney.FromPaise(paise);

        Assert.Equal(amount, result);
    }
}
