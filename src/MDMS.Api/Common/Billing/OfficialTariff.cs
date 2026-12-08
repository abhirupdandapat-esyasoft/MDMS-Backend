namespace MDMS.Api.Common.Billing;

public static class OfficialTariff
{
    public const string Version = "MDMS-PHASE3-V1";

    public const string Currency = "INR";

    public const decimal Slab1Limit = 100m;

    public const decimal Slab2Limit = 200m;

    public const decimal Slab1Rate = 3.50m;

    public const decimal Slab2Rate = 4.80m;

    public const decimal Slab3Rate = 6.00m;

    public const decimal FixedCharge = 50m;

    public const decimal TaxRate = 0.05m;

    public const decimal LateFee = 25m;

    public const int DueDay = 12;

    public const int DecimalPlaces = 2;
}