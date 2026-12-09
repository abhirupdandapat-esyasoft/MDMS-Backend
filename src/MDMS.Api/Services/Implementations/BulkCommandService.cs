using System.Text.Json;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Commands;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Commands;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using MDMS.Contracts.Commands;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class BulkCommandService(
    ApplicationDbContext context,
    ReadAccessScope scope) : IBulkCommandService
{
    public async Task<BulkCommandAcceptedDto> CreateAsync(
        CreateBulkCommandDto request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var actor = scope.Actor;
        EnsureAdministrator(actor);

        var meterIds = BulkCommandPolicy.NormalizeMeterIds(request.MeterIds);
        var key = BulkCommandPolicy.NormalizeIdempotencyKey(idempotencyKey);
        var fingerprint = BulkCommandPolicy.CreateFingerprint(request.CommandType, meterIds);

        await using var transaction =
            await context.Database.BeginTransactionAsync(cancellationToken);

        var lockKey = $"bulk-command:{actor.UserId}:{key}";
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))
            """,
            cancellationToken);

        var existing = await context.BulkCommandRequests.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.RequestedById == actor.UserId && x.IdempotencyKey == key,
                cancellationToken);

        if (existing is not null)
        {
            if (actor.IsZoneAdmin && existing.ZoneId != actor.ZoneId)
            {
                throw new ForbiddenException("Request is outside your zone.");
            }

            if (existing.RequestHash != fingerprint)
            {
                throw new ConflictException(
                    "Idempotency key was already used with a different request.");
            }

            var counts = await context.MeterCommands.AsNoTracking()
                .Where(x => x.BulkCommandRequestId == existing.Id)
                .GroupBy(x => x.Status)
                .Select(x => new { Status = x.Key, Count = x.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);
            var summary = ToSummary(existing, counts);
            await transaction.CommitAsync(cancellationToken);
            return ToAccepted(existing, summary.Status, isReplay: true);
        }

        var meters = await scope.Meters()
            .Where(x => meterIds.Contains(x.Id)
                && x.IsActive && x.Zone.IsActive && x.Owner.IsActive)
            .Select(x => new { x.Id, x.ZoneId })
            .ToListAsync(cancellationToken);

        if (meters.Count != meterIds.Length)
        {
            throw new ForbiddenException(
                "One or more meters are unavailable or outside your permitted scope.");
        }

        var now = DateTime.UtcNow;
        var requestId = Guid.NewGuid().ToString();
        var bulkRequest = new BulkCommandRequest
        {
            Id = requestId,
            RequestNumber = $"BCR-{requestId}",
            RequestedById = actor.UserId,
            ZoneId = actor.IsZoneAdmin ? actor.ZoneId : null,
            IdempotencyKey = key,
            RequestHash = fingerprint,
            CommandType = request.CommandType,
            TotalCommands = meters.Count,
            CreatedAt = now
        };

        context.BulkCommandRequests.Add(bulkRequest);

        foreach (var meter in meters)
        {
            var command = new MeterCommand
            {
                BulkCommandRequestId = bulkRequest.Id,
                MeterId = meter.Id,
                ZoneId = meter.ZoneId,
                CommandType = request.CommandType,
                Status = MeterCommandStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            };

            var message = new MeterCommandMessage(
                Guid.NewGuid().ToString(),
                command.Id,
                bulkRequest.Id,
                meter.Id,
                command.CommandType,
                now);

            context.MeterCommands.Add(command);
            context.CommandOutboxMessages.Add(new CommandOutboxMessage
            {
                Id = message.MessageId,
                MeterCommandId = command.Id,
                MessageType = CommandMessagingConstants.RoutingKey,
                PayloadJson = CommandMessageSerializer.Serialize(message),
                CreatedAt = now,
                AvailableAt = now
            });
        }

        context.AuditLogs.Add(new AuditLog
        {
            ActorId = actor.UserId,
            ZoneId = bulkRequest.ZoneId,
            Action = "CreateBulkCommand",
            ResourceType = nameof(BulkCommandRequest),
            ResourceId = bulkRequest.Id,
            Description = $"Submitted {meters.Count} {request.CommandType} commands.",
            Result = "Success",
            NewValues = JsonSerializer.Serialize(new
            {
                bulkRequest.Id,
                CommandType = bulkRequest.CommandType.ToString(),
                bulkRequest.TotalCommands
            }),
            CreatedAt = now
        });

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToAccepted(bulkRequest, nameof(BulkCommandStatus.Pending), isReplay: false);
    }

    public async Task<BulkCommandPageDto> GetHistoryAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = ScopedRequests();
        var total = await query.CountAsync(cancellationToken);
        var requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var ids = requests.Select(x => x.Id).ToArray();
        var counts = await context.MeterCommands.AsNoTracking()
            .Where(x => ids.Contains(x.BulkCommandRequestId))
            .GroupBy(x => new { x.BulkCommandRequestId, x.Status })
            .Select(x => new { x.Key.BulkCommandRequestId, x.Key.Status, Count = x.Count() })
            .ToListAsync(cancellationToken);
        var countsByRequest = counts.ToLookup(x => x.BulkCommandRequestId);

        var data = requests.Select(request => ToSummary(
            request,
            countsByRequest[request.Id].ToDictionary(x => x.Status, x => x.Count)))
            .ToList();

        return new BulkCommandPageDto(
            data, total, page, pageSize, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<BulkCommandDetailsDto?> GetDetailsAsync(
        string requestId,
        CancellationToken cancellationToken)
    {
        var request = await ScopedRequests()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken);

        if (request is null)
        {
            return null;
        }

        var rows = await context.MeterCommands.AsNoTracking()
            .Where(x => x.BulkCommandRequestId == requestId)
            .OrderBy(x => x.Meter.MeterNumber)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.MeterId,
                x.Meter.MeterNumber,
                x.CommandType,
                x.Status,
                x.ResultJson,
                x.ErrorMessage,
                x.CreatedAt,
                x.AttemptCount,
                x.StartedAt,
                x.CompletedAt,
                x.LastAttemptAt,
                x.ExecutionDurationMs
            })
            .ToListAsync(cancellationToken);

        var commands = rows.Select(x => new MeterCommandResultDto(
            x.Id,
            x.MeterId,
            x.MeterNumber,
            x.CommandType.ToString(),
            x.Status.ToString(),
            x.ResultJson,
            x.ErrorMessage,
            x.CreatedAt,
            x.AttemptCount,
            x.StartedAt,
            x.CompletedAt,
            x.LastAttemptAt,
            x.ExecutionDurationMs)).ToList();

        var counts = rows.GroupBy(x => x.Status).ToDictionary(x => x.Key, x => x.Count());
        return new BulkCommandDetailsDto(ToSummary(request, counts), commands);
    }

    private IQueryable<BulkCommandRequest> ScopedRequests()
    {
        var actor = scope.Actor;
        EnsureAdministrator(actor);

        var query = context.BulkCommandRequests.AsNoTracking();
        return actor.IsEnterpriseAdmin ? query : query.Where(x => x.ZoneId == actor.ZoneId);
    }

    private static void EnsureAdministrator(CurrentUser actor)
    {
        if (!actor.IsEnterpriseAdmin
            && (!actor.IsZoneAdmin || string.IsNullOrWhiteSpace(actor.ZoneId)))
        {
            throw new ForbiddenException("Bulk commands require administrator access.");
        }
    }

    private static BulkCommandSummaryDto ToSummary(
        BulkCommandRequest request,
        IReadOnlyDictionary<MeterCommandStatus, int> counts)
    {
        var pending = counts.GetValueOrDefault(MeterCommandStatus.Pending);
        var queued = counts.GetValueOrDefault(MeterCommandStatus.Queued);
        var processing = counts.GetValueOrDefault(MeterCommandStatus.Processing);
        var succeeded = counts.GetValueOrDefault(MeterCommandStatus.Succeeded);
        var failed = counts.GetValueOrDefault(MeterCommandStatus.Failed);
        var status = CommandLifecyclePolicy.GetBulkStatus(
            request.TotalCommands, pending, queued, processing, succeeded, failed);

        return new BulkCommandSummaryDto(
            request.Id,
            request.CommandType.ToString(),
            status.ToString(),
            request.TotalCommands,
            pending + queued + processing,
            succeeded,
            failed,
            request.CreatedAt,
            request.StartedAt,
            request.CompletedAt);
    }

    private static BulkCommandAcceptedDto ToAccepted(
        BulkCommandRequest request,
        string status,
        bool isReplay)
    {
        return new BulkCommandAcceptedDto(
            request.Id,
            request.CommandType.ToString(),
            status,
            request.TotalCommands,
            request.CreatedAt,
            isReplay,
            request.StartedAt,
            request.CompletedAt);
    }
}
