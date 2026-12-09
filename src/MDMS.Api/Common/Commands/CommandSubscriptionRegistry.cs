using System.Collections.Concurrent;

namespace MDMS.Api.Common.Commands;

public sealed record CommandSubscription(
    string ConnectionId,
    string RequestId,
    string UserId,
    string Role,
    string? ZoneId,
    string SessionId);

public sealed class CommandSubscriptionRegistry
{
    private readonly ConcurrentDictionary<string, CommandSubscription> _subscriptions = new();

    public void Add(CommandSubscription subscription) =>
        _subscriptions[subscription.ConnectionId] = subscription;

    public void Remove(string connectionId) =>
        _subscriptions.TryRemove(connectionId, out _);

    public CommandSubscription? Get(string connectionId) =>
        _subscriptions.TryGetValue(connectionId, out var subscription)
            ? subscription
            : null;

    public CommandSubscription[] GetAll() => _subscriptions.Values.ToArray();
}
