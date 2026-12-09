using MDMS.Api.Common.Commands;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Commands;
using MDMS.Api.Hubs;
using MDMS.Contracts.Commands;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.BackgroundServices;

public sealed class CommandStatusMonitor(
    IServiceScopeFactory scopeFactory,
    CommandSubscriptionRegistry registry,
    IHubContext<BulkCommandHub> hub,
    ILogger<CommandStatusMonitor> logger) : BackgroundService
{
    private readonly Dictionary<string, string> _previousSnapshots = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        logger.LogInformation("Command status monitor started.");
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { await MonitorAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception exception) { logger.LogError(exception, "Command status monitoring failed."); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        logger.LogInformation("Command status monitor stopped.");
    }

    private async Task MonitorAsync(CancellationToken cancellationToken)
    {
        var subscriptions = registry.GetAll();
        if (subscriptions.Length == 0) { _previousSnapshots.Clear(); return; }

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var authorizer = scope.ServiceProvider.GetRequiredService<CommandSubscriptionAuthorizer>();
        var authorized = new List<CommandSubscription>();

        foreach (var subscription in subscriptions)
        {
            if (registry.Get(subscription.ConnectionId) != subscription) continue;
            if (await authorizer.CanViewAsync(subscription, cancellationToken))
            {
                authorized.Add(subscription);
                continue;
            }

            if (registry.Get(subscription.ConnectionId) == subscription)
            {
                registry.Remove(subscription.ConnectionId);
                await hub.Groups.RemoveFromGroupAsync(subscription.ConnectionId,
                    CommandHubGroups.Request(subscription.RequestId), cancellationToken);
                await hub.Clients.Client(subscription.ConnectionId)
                    .SendAsync("CommandAccessRevoked", subscription.RequestId, cancellationToken);
            }
        }

        var requestIds = authorized.Select(x => x.RequestId).Distinct().ToArray();
        var activeIds = requestIds.ToHashSet();
        foreach (var oldId in _previousSnapshots.Keys.ToArray())
            if (!activeIds.Contains(oldId)) _previousSnapshots.Remove(oldId);
        if (requestIds.Length == 0) return;

        var rows = await db.MeterCommands.AsNoTracking()
            .Where(x => requestIds.Contains(x.BulkCommandRequestId))
            .GroupBy(x => x.BulkCommandRequestId)
            .Select(group => new
            {
                RequestId = group.Key,
                Total = group.Count(),
                Pending = group.Count(x => x.Status == MeterCommandStatus.Pending),
                Queued = group.Count(x => x.Status == MeterCommandStatus.Queued),
                Processing = group.Count(x => x.Status == MeterCommandStatus.Processing),
                Succeeded = group.Count(x => x.Status == MeterCommandStatus.Succeeded),
                Failed = group.Count(x => x.Status == MeterCommandStatus.Failed),
                LatestUpdate = group.Max(x => x.UpdatedAt),
                TotalAttempts = group.Sum(x => x.AttemptCount)
            }).ToListAsync(cancellationToken);

        foreach (var row in rows)
        {
            var snapshot = string.Join(":", row.Total, row.Pending, row.Queued,
                row.Processing, row.Succeeded, row.Failed, row.LatestUpdate.Ticks,
                row.TotalAttempts);
            if (_previousSnapshots.TryGetValue(row.RequestId, out var previous) && previous == snapshot)
                continue;

            var recipients = authorized.Where(x => x.RequestId == row.RequestId &&
                    registry.Get(x.ConnectionId) == x)
                .Select(x => x.ConnectionId).Distinct().ToArray();
            if (recipients.Length == 0) continue;

            var message = new BulkCommandChangedDto(row.RequestId, row.Total,
                row.Pending, row.Queued, row.Processing, row.Succeeded, row.Failed,
                DateTime.UtcNow);
            await hub.Clients.Clients(recipients).SendAsync(
                "BulkCommandChanged", message, cancellationToken);
            _previousSnapshots[row.RequestId] = snapshot;
            logger.LogDebug("Command status changed for request {RequestId}", row.RequestId);
        }
    }
}
