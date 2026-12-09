using MDMS.Api.Common.Commands;
using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandSubscriptionRegistryTests
{
    private static CommandSubscription Create(string connectionId, string requestId) =>
        new(connectionId, requestId, "user-001", "enterprise", null, Guid.NewGuid().ToString());

    [Fact]
    public void Add_RegistersSubscription()
    {
        var registry = new CommandSubscriptionRegistry();
        var subscription = Create("connection-001", "request-001");
        registry.Add(subscription);
        Assert.Equal(subscription, registry.Get("connection-001"));
    }

    [Fact]
    public void Remove_DeletesSubscription()
    {
        var registry = new CommandSubscriptionRegistry();
        registry.Add(Create("connection-001", "request-001"));
        registry.Remove("connection-001");
        Assert.Null(registry.Get("connection-001"));
    }

    [Fact]
    public void Add_ReplacesPreviousSubscription()
    {
        var registry = new CommandSubscriptionRegistry();
        registry.Add(Create("connection-001", "request-001"));
        registry.Add(Create("connection-001", "request-002"));
        Assert.Equal("request-002", registry.Get("connection-001")?.RequestId);
        Assert.Single(registry.GetAll());
    }

    [Fact]
    public void MultipleConnections_AreIndependent()
    {
        var registry = new CommandSubscriptionRegistry();
        registry.Add(Create("connection-001", "request-001"));
        registry.Add(Create("connection-002", "request-001"));
        registry.Remove("connection-001");
        Assert.Single(registry.GetAll());
        Assert.NotNull(registry.Get("connection-002"));
    }

    [Fact]
    public void Remove_UnknownConnection_IsSafe()
    {
        var registry = new CommandSubscriptionRegistry();
        registry.Remove("unknown");
        Assert.Empty(registry.GetAll());
    }

    [Fact]
    public async Task ConcurrentAdds_AreThreadSafe()
    {
        var registry = new CommandSubscriptionRegistry();
        var tasks = Enumerable.Range(1, 100).Select(index => Task.Run(() =>
            registry.Add(Create($"connection-{index}", "request-001"))));
        await Task.WhenAll(tasks);
        Assert.Equal(100, registry.GetAll().Length);
    }
}
