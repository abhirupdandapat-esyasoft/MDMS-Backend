using MDMS.Api.Authorization;
using MDMS.Api.Common.Commands;
using MDMS.Api.Data;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Implementations;
using MDMS.Contracts.Commands;
using MDMS.Worker.Configuration;
using MDMS.Worker.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Worker.Services;

public sealed class CommandProcessor(
    ApplicationDbContext context,
    IMeterCommandExecutor executor,
    PermissionService permissions,
    IOptions<WorkerOptions> options,
    ILogger<CommandProcessor> logger) : ICommandProcessor
{
    private static readonly string WorkerId = Guid.NewGuid().ToString();
    private readonly WorkerOptions _options = options.Value;

    public async Task<CommandDeliveryResult> ProcessAsync(
        MeterCommandMessage message,
        CancellationToken cancellationToken)
    {
        var (claim, earlyResult) = await ClaimAsync(message, cancellationToken);
        if (earlyResult is not null)
        {
            return earlyResult;
        }

        CommandExecutionResult result;
        var transient = false;
        var ownedClaim = claim ?? throw new InvalidOperationException("Command claim is missing.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.ExecutionTimeoutSeconds));

        try
        {
            result = await ExecuteAuthorizedAsync(ownedClaim, timeout.Token);
            timeout.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            transient = true;
            result = CommandExecutionResult.Failed("Command execution timed out.");
        }
        catch (Exception exception)
        {
            transient = CommandRetryPolicy.IsTransient(exception);
            logger.LogWarning(exception, "Execution attempt {Attempt} failed for {CommandId}.",
                ownedClaim.AttemptCount, ownedClaim.CommandId);
            result = CommandExecutionResult.Failed(transient
                ? "Temporary execution failure."
                : "Unexpected command execution failure.");
        }

        return await FinalizeAsync(ownedClaim, result, transient, cancellationToken);
    }

    private async Task<(CommandClaim? Claim, CommandDeliveryResult? Result)> ClaimAsync(
        MeterCommandMessage message,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await LockRequestAsync(message.BulkRequestId, cancellationToken);
        var command = await FindCommandAsync(message.CommandId, cancellationToken);

        if (command is null
            || command.BulkCommandRequestId != message.BulkRequestId
            || command.MeterId != message.MeterId
            || command.CommandType != message.CommandType
            || command.BulkCommandRequest.CommandType != message.CommandType)
        {
            logger.LogWarning("Message does not match database command {CommandId}.", message.CommandId);
            return (null, new(CommandDeliveryOutcome.InvalidMessage));
        }

        if (!await context.CommandOutboxMessages.AsNoTracking().AnyAsync(
            x => x.Id == message.MessageId && x.MeterCommandId == command.Id
                && x.MessageType == CommandMessagingConstants.RoutingKey, cancellationToken))
        {
            return (null, new(CommandDeliveryOutcome.InvalidMessage));
        }

        if (CommandLifecyclePolicy.IsTerminal(command.Status))
        {
            logger.LogInformation("Duplicate command {CommandId} ignored.", command.Id);
            return (null, new(CommandDeliveryOutcome.AlreadyCompleted, command.AttemptCount));
        }

        var now = DateTime.UtcNow;
        if (command.Status == MeterCommandStatus.Processing && command.LeaseExpiresAt > now)
        {
            return (null, WaitUntil(command, command.LeaseExpiresAt.Value, now,
                CommandDeliveryOutcome.LeaseBusy));
        }

        if (command.NextAttemptAt > now)
        {
            return (null, WaitUntil(command, command.NextAttemptAt.Value, now,
                CommandDeliveryOutcome.Retry));
        }

        if (!CanRetry(command))
        {
            var failure = CommandExecutionResult.Failed("Maximum execution attempts exceeded.");
            await CompleteAsync(command, failure, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (null, new(CommandDeliveryOutcome.Completed, command.AttemptCount));
        }

        var token = Guid.NewGuid().ToString("N");
        command.Status = MeterCommandStatus.Processing;
        command.WorkerId = WorkerId;
        command.ProcessingToken = token;
        command.LeaseExpiresAt = now.AddSeconds(_options.ProcessingLeaseSeconds);
        command.AttemptCount++;
        command.StartedAt ??= now;
        command.LastAttemptAt = now;
        command.UpdatedAt = now;
        command.NextAttemptAt = null;
        command.ErrorCode = null;
        command.ErrorMessage = null;
        command.BulkCommandRequest.StartedAt ??= command.StartedAt;
        command.BulkCommandRequest.CompletedAt = null;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var claim = new CommandClaim(command.Id, command.BulkCommandRequestId, command.MeterId,
            command.CommandType, token, command.AttemptCount);
        context.ChangeTracker.Clear();

        logger.LogInformation("Claimed command {CommandId}, attempt {Attempt}.",
            claim.CommandId, claim.AttemptCount);
        return (claim, null);
    }

    private async Task<CommandDeliveryResult> FinalizeAsync(
        CommandClaim claim,
        CommandExecutionResult result,
        bool transient,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await LockRequestAsync(claim.BulkRequestId, cancellationToken);
        var command = await FindCommandAsync(claim.CommandId, cancellationToken);

        if (command is null)
        {
            return new(CommandDeliveryOutcome.InvalidMessage);
        }

        if (CommandLifecyclePolicy.IsTerminal(command.Status))
        {
            return new(CommandDeliveryOutcome.AlreadyCompleted, command.AttemptCount);
        }

        var now = DateTime.UtcNow;
        if (command.Status != MeterCommandStatus.Processing
            || command.ProcessingToken != claim.ProcessingToken
            || !CommandRetryPolicy.HasActiveLease(command.LeaseExpiresAt, now))
        {
            return new(CommandDeliveryOutcome.LeaseBusy, command.AttemptCount, _options.RetryDelaySeconds);
        }

        if (!result.Success && transient && CanRetry(command))
        {
            var delay = CommandRetryPolicy.GetDelay(command.AttemptCount, _options.RetryDelaySeconds);
            command.Status = MeterCommandStatus.Queued;
            command.QueuedAt = now;
            command.UpdatedAt = now;
            command.NextAttemptAt = now.Add(delay);
            command.ResultJson = null;
            command.ErrorMessage = result.ErrorMessage;
            ClearLease(command);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogWarning("Command {CommandId} scheduled for retry after {Delay}s.",
                command.Id, delay.TotalSeconds);
            return new(CommandDeliveryOutcome.Retry, command.AttemptCount, (int)delay.TotalSeconds);
        }

        await CompleteAsync(command, result, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Command {CommandId} completed with {Status} after {Attempts} attempts.",
            command.Id, command.Status, command.AttemptCount);
        return new(CommandDeliveryOutcome.Completed, command.AttemptCount);
    }

    private async Task CompleteAsync(
        MeterCommand command,
        CommandExecutionResult result,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var request = command.BulkCommandRequest;
        command.Status = result.Success ? MeterCommandStatus.Succeeded : MeterCommandStatus.Failed;
        command.ResultJson = result.Result;
        command.ErrorMessage = result.ErrorMessage;
        command.CompletedAt = now;
        command.UpdatedAt = now;
        command.NextAttemptAt = null;
        command.ExecutionDurationMs = command.StartedAt is { } start
            ? Math.Max(0, (long)(now - start).TotalMilliseconds) : null;
        ClearLease(command);

        context.AuditLogs.Add(new AuditLog
        {
            ZoneId = command.ZoneId,
            Action = "ExecuteMeterCommand",
            ResourceType = nameof(MeterCommand),
            ResourceId = command.Id,
            Description = $"Command {command.CommandType} for meter {command.MeterId} "
                + $"completed after {command.AttemptCount} attempts. Requested by {request.RequestedById}.",
            Result = result.Success ? "Success" : "Failed",
            CreatedAt = now
        });

        var hasOtherUnfinished = await context.MeterCommands.AsNoTracking().AnyAsync(
            x => x.BulkCommandRequestId == request.Id && x.Id != command.Id
                && x.Status != MeterCommandStatus.Succeeded && x.Status != MeterCommandStatus.Failed,
            cancellationToken);
        if (!hasOtherUnfinished)
        {
            request.CompletedAt = now;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<CommandExecutionResult> ExecuteAuthorizedAsync(
        CommandClaim claim,
        CancellationToken cancellationToken)
    {
        var scope = await context.MeterCommands.AsNoTracking()
            .Where(x => x.Id == claim.CommandId)
            .Select(x => new
            {
                RequestZone = x.BulkCommandRequest.ZoneId,
                ActorRole = x.BulkCommandRequest.RequestedBy.Role,
                ActorActive = x.BulkCommandRequest.RequestedBy.IsActive,
                ActorZone = x.BulkCommandRequest.RequestedBy.ZoneId,
                StoredZone = x.ZoneId,
                MeterZone = x.Meter.ZoneId,
                OwnerRole = x.Meter.Owner.Role
            })
            .SingleAsync(cancellationToken);

        var permitted = scope.ActorActive && scope.MeterZone == scope.StoredZone && (
            scope.RequestZone is null
                ? scope.ActorRole == UserRole.EnterpriseAdmin
                : scope.ActorRole == UserRole.ZoneAdmin && scope.ActorZone == scope.RequestZone
                    && scope.MeterZone == scope.RequestZone && scope.OwnerRole == UserRole.EndUser
                    && await permissions.IsAllowedAsync(
                        UserRole.ZoneAdmin, PermissionCatalog.BulkCommandsCreate, cancellationToken));

        return permitted
            ? await executor.ExecuteAsync(claim.MeterId, claim.CommandType, cancellationToken)
            : CommandExecutionResult.Failed("Command authorization scope is no longer valid.");
    }

    private bool CanRetry(MeterCommand command) =>
        CommandRetryPolicy.CanRetry(command.AttemptCount, Math.Min(command.MaxAttempts, _options.MaxAttempts));

    private Task<MeterCommand?> FindCommandAsync(string commandId, CancellationToken cancellationToken) =>
        context.MeterCommands.Include(x => x.BulkCommandRequest)
            .SingleOrDefaultAsync(x => x.Id == commandId, cancellationToken);

    private Task LockRequestAsync(string requestId, CancellationToken cancellationToken)
    {
        var key = $"bulk-command-worker:{requestId}";
        return context.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))""", cancellationToken);
    }

    private static void ClearLease(MeterCommand command)
    {
        command.WorkerId = null;
        command.ProcessingToken = null;
        command.LeaseExpiresAt = null;
    }

    private static CommandDeliveryResult WaitUntil(
        MeterCommand command, DateTime target, DateTime now, CommandDeliveryOutcome outcome) =>
        new(outcome, command.AttemptCount, (int)Math.Clamp(Math.Ceiling((target - now).TotalSeconds), 1, 600));
}
