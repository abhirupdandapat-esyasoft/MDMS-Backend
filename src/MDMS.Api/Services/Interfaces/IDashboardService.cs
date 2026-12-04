using MDMS.Api.DTOs.Analytics;

namespace MDMS.Api.Services.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardStats> GetAdminStatsAsync(
        CancellationToken ct = default);

    Task<CustomerDashboardStats> GetCustomerStatsAsync(
        string meterId,
        CancellationToken ct = default);

    Task<List<UserStatusSnapshot>> GetUserHistoryAsync(
        CancellationToken ct = default);
}