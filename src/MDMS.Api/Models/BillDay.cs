namespace MDMS.Api.Models;

public class BillDay
{
    public long Id { get; set; }

    public string BillId { get; set; } =
        string.Empty;

    public DateOnly Date { get; set; }

    public decimal Reading { get; set; }

    public decimal ConsumptionKwh { get; set; }

    public decimal Cost { get; set; }

    public decimal? EnergyCharge { get; set; }

    public decimal? FixedCharge { get; set; }

    public decimal? TaxAmount { get; set; }

    public decimal? LateFee { get; set; }

    public string Notes { get; set; } =
        string.Empty;

    public Bill Bill { get; set; } = null!;
}