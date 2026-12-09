using MDMS.Api.Common.Commands;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using MDMS.Contracts.Commands;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class CommandOutboxService
    : ICommandOutboxService
{
    private static readonly string PublisherId = Guid.NewGuid().ToString();

    private readonly ApplicationDbContext _context;

    private readonly IMeterCommandPublisher _publisher;

    private readonly CommandOutboxOptions _options;

    private readonly ILogger<CommandOutboxService> _logger;

    public CommandOutboxService(
        ApplicationDbContext context,
        IMeterCommandPublisher publisher,
        IOptions<CommandOutboxOptions> options,
        ILogger<CommandOutboxService> logger)
    {
        _context = context;
        _publisher = publisher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> DispatchAsync(
        CancellationToken cancellationToken)
    {
        var published = 0;

        for (var i = 0; i < _options.BatchSize; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = DateTime.UtcNow;

            var candidate = await _context
                .CommandOutboxMessages
                .AsNoTracking()
                .Where(x =>
                    x.PublishedAt == null

                    && x.AvailableAt <= now

                    && (
                        x.LeaseExpiresAt == null
                        || x.LeaseExpiresAt <= now
                    ))
                .OrderBy(x => x.AvailableAt)
                .ThenBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Select(x => x.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (candidate is null)
            {
                break;
            }

            var lockId = Guid.NewGuid().ToString();

            var lockedUntil =
                now.AddSeconds(_options.LeaseSeconds);

            var claimed = await _context
                .CommandOutboxMessages
                .Where(x =>
                    x.Id == candidate

                    && x.PublishedAt == null

                    && x.AvailableAt <= now

                    && (
                        x.LeaseExpiresAt == null
                        || x.LeaseExpiresAt <= now
                    ))
                .ExecuteUpdateAsync(
                    setters => setters

                        .SetProperty(
                            x => x.PublishToken,
                            lockId)

                        .SetProperty(
                            x => x.LeaseExpiresAt,
                            lockedUntil)

                        .SetProperty(
                            x => x.PublishAttempts,
                            x => x.PublishAttempts + 1)

                        .SetProperty(
                            x => x.LastAttemptAt,
                            now)

                        .SetProperty(
                            x => x.PublisherId,
                            PublisherId),

                    cancellationToken);

            if (claimed == 0)
            {
                continue;
            }

            var row = await _context
                .CommandOutboxMessages
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == candidate
                        && x.PublishToken == lockId,
                    cancellationToken);

            if (row is null)
            {
                continue;
            }

            var success = await PublishOneAsync(
                row,
                lockId,
                cancellationToken);

            if (success)
            {
                published++;
            }
        }

        return published;
    }

    private async Task<bool> PublishOneAsync(
        CommandOutboxMessage row,
        string lockId,
        CancellationToken cancellationToken)
    {
        try
        {
            var message =
                CommandMessageSerializer.Deserialize(
                    row.PayloadJson);

            await _publisher.PublishAsync(
                message,
                cancellationToken);

            var now = DateTime.UtcNow;

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            var updated = await _context
                .CommandOutboxMessages
                .Where(x =>
                    x.Id == row.Id
                    && x.PublishToken == lockId
                    && x.PublishedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters

                        .SetProperty(
                            x => x.PublishedAt,
                            now)

                        .SetProperty(
                            x => x.PublishToken,
                            (string?)null)

                        .SetProperty(
                            x => x.LeaseExpiresAt,
                            (DateTime?)null)

                        .SetProperty(
                            x => x.PublisherId,
                            (string?)null)

                        .SetProperty(
                            x => x.LastError,
                            (string?)null),

                    cancellationToken);

            if (updated == 0)
            {
                _logger.LogWarning(
                    "Outbox lease lost for {MessageId}.",
                    row.Id);

                return false;
            }

            await _context.MeterCommands
                .Where(x => x.Id == row.MeterCommandId && x.Status == MeterCommandStatus.Pending)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Status, MeterCommandStatus.Queued)
                        .SetProperty(x => x.QueuedAt, now)
                        .SetProperty(x => x.UpdatedAt, now),
                    cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Published outbox message {MessageId}.",
                row.Id);

            return true;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var delay = OutboxRetryPolicy.GetDelay(
                row.PublishAttempts,
                _options.InitialRetrySeconds,
                _options.MaximumRetrySeconds);

            var nextAttempt =
                DateTime.UtcNow.Add(delay);

            var error =
                $"Publishing failed: " +
                exception.GetType().Name;

            await _context.CommandOutboxMessages
                .Where(x =>
                    x.Id == row.Id
                    && x.PublishToken == lockId
                    && x.PublishedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters

                        .SetProperty(
                            x => x.AvailableAt,
                            nextAttempt)

                        .SetProperty(
                            x => x.LastError,
                            error)

                        .SetProperty(
                            x => x.PublishToken,
                            (string?)null)

                        .SetProperty(
                            x => x.LeaseExpiresAt,
                            (DateTime?)null)

                        .SetProperty(
                            x => x.PublisherId,
                            (string?)null),

                    cancellationToken);

            _logger.LogWarning(
                exception,
                "Outbox message {MessageId} failed. " +
                "Retry scheduled after {DelaySeconds} seconds.",
                row.Id,
                delay.TotalSeconds);

            return false;
        }
    }
}
