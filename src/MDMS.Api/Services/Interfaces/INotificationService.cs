namespace MDMS.Api.Services.Interfaces;

public interface INotificationService
{
    Task<int> GetUnreadCountAsync(
        CancellationToken ct = default);

    Task MarkAsReadAsync(
        string id,
        CancellationToken ct = default);

    Task<int> MarkAllAsReadAsync(
        CancellationToken ct = default);
}