namespace MDMS.Api.Models;

public class CustomerBudget
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string UserId { get; set; } =
        string.Empty;

    public DateOnly MonthStart { get; set; }

    public decimal MonthlyLimit { get; set; }

    public int WarningPercentage { get; set; } = 80;

    public bool IsEnabled { get; set; } = true;

    public DateTime? WarningNotifiedAt { get; set; }

    public DateTime? ExceededNotifiedAt { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } =
        DateTime.UtcNow;

    public User User { get; set; } = null!;
}