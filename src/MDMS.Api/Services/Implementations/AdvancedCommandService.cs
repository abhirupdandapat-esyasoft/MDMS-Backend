using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Commands;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Commands;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using MDMS.Contracts.Commands;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class AdvancedCommandService : IAdvancedCommandService
{
    private readonly ApplicationDbContext _db;
    private readonly IBulkCommandService _bulkCommands;
    private readonly ICurrentUserService _currentUser;

    public AdvancedCommandService(
        ApplicationDbContext db,
        IBulkCommandService bulkCommands,
        ICurrentUserService currentUser)
    {
        _db = db;
        _bulkCommands = bulkCommands;
        _currentUser = currentUser;
    }

    private async Task<BulkCommandRequest?> GetRequestAsync(
        string requestId,
        CancellationToken cancellationToken)
    {
        var details = await _bulkCommands.GetDetailsAsync(requestId, cancellationToken);
        if (details is null) return null;
        return await _db.BulkCommandRequests.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken);
    }

    public async Task<BulkCommandAcceptedDto?> RetryAsync(
        string requestId,
        RetryBulkCommandDto dto,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var request = await GetRequestAsync(requestId, cancellationToken);
        if (request is null) return null;

        var commands = await _db.MeterCommands.AsNoTracking()
            .Where(x => x.BulkCommandRequestId == requestId)
            .ToListAsync(cancellationToken);
        if (commands.Any(x => !CommandLifecyclePolicy.IsTerminal(x.Status)))
            throw new ArgumentException("Wait until the original request completes.");

        var failed = commands.Where(x => x.Status == MeterCommandStatus.Failed).ToList();
        if (failed.Count == 0)
            throw new ArgumentException("There are no failed commands to retry.");

        if (dto.CommandIds is not null)
        {
            if (dto.CommandIds.Count == 0)
                throw new ArgumentException("Select at least one failed command.");
            var selected = dto.CommandIds.Distinct(StringComparer.Ordinal)
                .ToHashSet(StringComparer.Ordinal);
            failed = failed.Where(x => selected.Contains(x.Id)).ToList();
            if (failed.Count != selected.Count)
                throw new ArgumentException("One or more selected commands are invalid.");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 100)
            throw new ArgumentException("A valid Idempotency-Key is required.");

        var scopedKey = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"retry:{requestId}:{idempotencyKey}")));
        var createDto = new CreateBulkCommandDto
        {
            CommandType = request.CommandType,
            MeterIds = failed.Select(x => x.MeterId)
                .Distinct(StringComparer.Ordinal).ToList()
        };
        var result = await _bulkCommands.CreateAsync(createDto, scopedKey, cancellationToken);

        if (!result.IsReplay)
        {
            var actor = _currentUser.GetRequired();
            _db.AuditLogs.Add(new AuditLog
            {
                ActorId = actor.UserId,
                ZoneId = actor.ZoneId,
                Action = "RetryBulkCommand",
                ResourceType = nameof(BulkCommandRequest),
                ResourceId = result.RequestId,
                Description = $"Retried {failed.Count} failed commands from request {requestId}.",
                Result = "Success",
                NewValues = JsonSerializer.Serialize(new
                {
                    OriginalRequestId = requestId,
                    NewRequestId = result.RequestId,
                    RetriedCommandIds = failed.Select(x => x.Id).ToArray()
                }),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
        return result;
    }

    public async Task<CommandAnalyticsDto?> GetAnalyticsAsync(
        string requestId,
        CancellationToken cancellationToken = default)
    {
        if (await GetRequestAsync(requestId, cancellationToken) is null) return null;
        var commands = await _db.MeterCommands.AsNoTracking()
            .Where(x => x.BulkCommandRequestId == requestId)
            .ToListAsync(cancellationToken);
        return CommandAnalyticsCalculator.Calculate(requestId, commands);
    }

    public async Task<CommandCsvResult?> ExportAsync(
        string requestId,
        CancellationToken cancellationToken = default)
    {
        var request = await GetRequestAsync(requestId, cancellationToken);
        if (request is null) return null;
        var commands = await _db.MeterCommands.AsNoTracking()
            .Include(x => x.Meter)
            .Where(x => x.BulkCommandRequestId == requestId)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
        var content = CommandCsvExporter.Export(commands);
        var actor = _currentUser.GetRequired();
        _db.AuditLogs.Add(new AuditLog
        {
            ActorId = actor.UserId,
            ZoneId = actor.ZoneId,
            Action = "ExportBulkCommand",
            ResourceType = nameof(BulkCommandRequest),
            ResourceId = requestId,
            Description = $"Exported {commands.Count} command results.",
            Result = "Success",
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return new CommandCsvResult(content, $"bulk-commands-{request.Id}.csv");
    }
}
