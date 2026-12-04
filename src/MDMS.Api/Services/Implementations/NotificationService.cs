using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class NotificationService
    : INotificationService
{
    private readonly ReadAccessScope _scope;

    public NotificationService(
        ReadAccessScope scope)
    {
        _scope = scope;
    }

    public Task<int> GetUnreadCountAsync(
        CancellationToken ct = default)
    {
        return _scope.Notifications()
            .CountAsync(
                x => !x.IsRead,
                ct);
    }

    public async Task MarkAsReadAsync(
        string id,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var affected = await _scope.Notifications()
            .Where(x =>
                x.Id == id
                && !x.IsRead)

            .ExecuteUpdateAsync(
                setters => setters

                    .SetProperty(
                        x => x.IsRead,
                        true)

                    .SetProperty(
                        x => x.ReadAt,
                        (DateTime?)now),

                ct);

        if (affected == 0)
        {
            var exists = await _scope.Notifications()
                .AnyAsync(
                    x => x.Id == id,
                    ct);

            if (!exists)
            {
                throw new NotFoundException(
                    "Notification not found.");
            }
        }
    }

    public Task<int> MarkAllAsReadAsync(
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        return _scope.Notifications()
            .Where(x => !x.IsRead)

            .ExecuteUpdateAsync(
                setters => setters

                    .SetProperty(
                        x => x.IsRead,
                        true)

                    .SetProperty(
                        x => x.ReadAt,
                        (DateTime?)now),

                ct);
    }
}