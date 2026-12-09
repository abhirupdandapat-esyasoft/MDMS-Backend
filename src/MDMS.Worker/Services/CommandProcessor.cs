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

    public async Task<CommandDeliveryOutcome> ProcessAsync(
        MeterCommandMessage message,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await context.Database.BeginTransactionAsync(cancellationToken);

        var lockKey = $"bulk-command-worker:{message.BulkRequestId}";
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))
            """,
            cancellationToken);

        var command = await context.MeterCommands
            .Include(x => x.BulkCommandRequest)
            .SingleOrDefaultAsync(x => x.Id == message.CommandId, cancellationToken);

        if (command is null
            || command.BulkCommandRequestId != message.BulkRequestId
            || command.MeterId != message.MeterId
            || command.CommandType != message.CommandType
            || command.BulkCommandRequest.CommandType != message.CommandType)
        {
            logger.LogWarning("Message does not match database command {CommandId}.", message.CommandId);
            return CommandDeliveryOutcome.InvalidMessage;
        }

        var outboxExists = await context.CommandOutboxMessages.AsNoTracking()
            .AnyAsync(
                x => x.Id == message.MessageId
                    && x.MeterCommandId == command.Id
                    && x.MessageType == CommandMessagingConstants.RoutingKey,
                cancellationToken);

        if (!outboxExists)
        {
            logger.LogWarning("Message {MessageId} has no matching command outbox entry.", message.MessageId);
            return CommandDeliveryOutcome.InvalidMessage;
        }

        if (CommandLifecyclePolicy.IsTerminal(command.Status))
        {
            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Duplicate command {CommandId} ignored.", command.Id);
            return CommandDeliveryOutcome.AlreadyCompleted;
        }

        var now = DateTime.UtcNow;
        command.Status = MeterCommandStatus.Processing;
        command.WorkerId = WorkerId;
        command.ProcessingToken = Guid.NewGuid().ToString();
        command.LeaseExpiresAt = now.AddSeconds(options.Value.ShutdownTimeoutSeconds);
        command.StartedAt ??= now;
        command.UpdatedAt = now;

        await context.SaveChangesAsync(cancellationToken);

        var result = await ExecuteAuthorizedAsync(command, cancellationToken);
        var completedAt = DateTime.UtcNow;
        command.Status = result.Success ? MeterCommandStatus.Succeeded : MeterCommandStatus.Failed;
        command.ResultJson = result.Result;
        command.ErrorMessage = result.ErrorMessage;
        command.CompletedAt = completedAt;
        command.UpdatedAt = completedAt;
        command.WorkerId = null;
        command.ProcessingToken = null;
        command.LeaseExpiresAt = null;

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Command {CommandId} completed with status {Status}.", command.Id, command.Status);
        return CommandDeliveryOutcome.Completed;
    }

    private async Task<CommandExecutionResult> ExecuteAuthorizedAsync(
        MeterCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.BulkCommandRequest;
        var actor = await context.Users.AsNoTracking()
            .Where(x => x.Id == request.RequestedById && x.IsActive)
            .Select(x => new { x.Role, x.ZoneId })
            .SingleOrDefaultAsync(cancellationToken);

        var permitted = actor is not null && (
            request.ZoneId is null
                ? actor.Role == UserRole.EnterpriseAdmin
                : actor.Role == UserRole.ZoneAdmin
                    && actor.ZoneId == request.ZoneId
                    && command.ZoneId == request.ZoneId
                    && await permissions.IsAllowedAsync(
                        UserRole.ZoneAdmin, PermissionCatalog.BulkCommandsCreate, cancellationToken));

        if (permitted)
        {
            permitted = await context.Meters.AsNoTracking().AnyAsync(
                x => x.Id == command.MeterId
                    && x.ZoneId == command.ZoneId
                    && (request.ZoneId == null || x.Owner.Role == UserRole.EndUser),
                cancellationToken);
        }

        return permitted
            ? await executor.ExecuteAsync(command.MeterId, command.CommandType, cancellationToken)
            : CommandExecutionResult.Failed("Command authorization scope is no longer valid.");
    }
}
