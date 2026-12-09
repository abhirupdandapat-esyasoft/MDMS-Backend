using MDMS.Api.Data;
using MDMS.Api.Models;

namespace MDMS.Api.Services.Implementations;

public sealed class AuditEventWriter
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<AuditEventWriter> _logger;

    public AuditEventWriter(
        IServiceScopeFactory scopeFactory,
        ILogger<AuditEventWriter> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task WriteAsync(
        string? actorId,
        string? zoneId,
        string action,
        string resourceType,
        string resourceId,
        string description,
        string result)
    {
        try
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5));

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            context.AuditLogs.Add(
                new AuditLog
                {
                    ActorId = actorId,
                    ZoneId = zoneId,
                    Action = action,
                    ResourceType = resourceType,
                    ResourceId = resourceId,
                    Description = description,
                    Result = result,
                    CreatedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync(
                timeout.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Audit write failed for {Action} " +
                "on {ResourceType}: {ErrorType}",
                action,
                resourceType,
                ex.GetType().Name);
        }
    }
}