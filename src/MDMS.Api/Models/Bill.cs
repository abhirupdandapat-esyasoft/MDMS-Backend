
using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class Bill
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string BillNumber { get; set; } =
        string.Empty;

    public string UserId { get; set; } =
        string.Empty;

    public string MeterId { get; set; } =
        string.Empty;

    public string ZoneId { get; set; } =
        string.Empty;

    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public DateOnly DueDate { get; set; }

    public DateOnly? PaidDate { get; set; }

    public decimal ConsumptionKwh { get; set; }

    public decimal Amount { get; set; }

    public decimal? EnergyCharge { get; set; }

    public decimal? FixedCharge { get; set; }

    public decimal? TaxAmount { get; set; }

    public decimal LateFee { get; set; }

    public decimal? Slab1Units { get; set; }

    public decimal? Slab2Units { get; set; }

    public decimal? Slab3Units { get; set; }

    public decimal? Slab1Charge { get; set; }

    public decimal? Slab2Charge { get; set; }

    public decimal? Slab3Charge { get; set; }

    public string? TariffVersion { get; set; }

    public DateTime? GeneratedAt { get; set; }

    public DateTime? LateFeeAppliedAt { get; set; }

    public string? GeneratedById { get; set; }

    public BillStatus Status { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public User User { get; set; } = null!;

    public Meter Meter { get; set; } = null!;

    public Zone Zone { get; set; } = null!;

    public User? GeneratedBy { get; set; }

    public ICollection<BillDay> BillDays { get; set; }
        = new List<BillDay>();

    public ICollection<PaymentOrder> PaymentOrders
        { get; set; } = new List<PaymentOrder>();
}
