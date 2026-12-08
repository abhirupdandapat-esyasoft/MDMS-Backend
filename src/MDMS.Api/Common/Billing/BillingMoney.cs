namespace MDMS.Api.Common.Billing;

public static class BillingMoney
{
    public static decimal Round(decimal amount)
    {
        return decimal.Round(
            amount,
            OfficialTariff.DecimalPlaces,
            MidpointRounding.AwayFromZero);
    }

    public static long ToPaise(decimal amount)
    {
        if (amount < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount));
        }

        if (amount != Round(amount))
        {
            throw new ArgumentException(
                "Amount must have at most two decimal places.",
                nameof(amount));
        }

        return checked((long)(amount * 100m));
    }

    public static decimal FromPaise(long amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount));
        }

        return amount / 100m;
    }
}