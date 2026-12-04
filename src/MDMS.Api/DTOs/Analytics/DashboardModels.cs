namespace MDMS.Api.DTOs.Analytics;

public sealed record AdminDashboardStats(
    int TotalZones,
    int ActiveZones,
    int TotalMeters,
    int ActiveMeters,
    int TotalUsers,
    int ActiveUsers,
    int TotalCustomers,
    int ActiveCustomers,
    int OpenAlerts,
    int CriticalAlerts);

public sealed record BillSummaryItem(
    string Id,
    decimal Consumption,
    decimal Amount,
    DateOnly PeriodStart,
    DateOnly DueDate,
    DateOnly? PaidDate);

public sealed record CustomerDashboardStats(
    string MeterId,
    BillSummaryItem? LatestBill,
    decimal Outstanding,
    BillSummaryItem? LastPayment);

public sealed record UserStatusSnapshot(
    string Id,
    int Year,
    int Active,
    int Deactivated);