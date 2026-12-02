using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Common;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Diagnostics;

public static class ArchitectureVerifier
{
    public static async Task RunAsync(
        IServiceProvider services,
        CancellationToken ct = default)
    {
        var unitOfWork = services
            .GetRequiredService<IUnitOfWork>();

        var meterService = services
            .GetRequiredService<IMeterService>();

        Console.WriteLine(
            "Starting architecture verification...");

        var page = await meterService.GetPageAsync(
            new PageRequest(1, 5),
            ct);

        if (page.Data.Count == 0)
        {
            throw new InvalidOperationException(
                "No meters found. Complete Chunk 03 first.");
        }

        if (page.Data.Count != Math.Min(5, page.Items))
        {
            throw new InvalidOperationException(
                "Pagination verification failed.");
        }

        Console.WriteLine(
            $"Pagination: PASSED. Total meters: {page.Items}");

        var firstMeter = page.Data[0];

        var meter = await meterService.GetByIdAsync(
            firstMeter.Id,
            ct);

        if (meter.Id != firstMeter.Id
            || string.IsNullOrWhiteSpace(meter.OwnerName)
            || string.IsNullOrWhiteSpace(meter.ZoneName))
        {
            throw new InvalidOperationException(
                "Meter DTO verification failed.");
        }

        Console.WriteLine("Meter DTO mapping: PASSED");

        var owner = await unitOfWork.Users.Query()
            .FirstAsync(x => x.Id == meter.OwnerId, ct);

        var user = await unitOfWork.Users
            .FindByEmailAsync(owner.Email, ct: ct);

        if (user?.Id != owner.Id)
        {
            throw new InvalidOperationException(
                "User repository verification failed.");
        }

        Console.WriteLine("User repository: PASSED");

        try
        {
            await meterService.GetByIdAsync(
                Guid.NewGuid().ToString(),
                ct);

            throw new InvalidOperationException(
                "Expected NotFoundException.");
        }
        catch (NotFoundException)
        {
            Console.WriteLine(
                "NotFoundException: PASSED");
        }

        try
        {
            await meterService.GetPageAsync(
                new PageRequest(0, 5),
                ct);

            throw new InvalidOperationException(
                "Expected validation exception.");
        }
        catch (RequestValidationException)
        {
            Console.WriteLine(
                "Pagination validation: PASSED");
        }

        await VerifyRollbackAsync(
            unitOfWork,
            meter.Id,
            ct);

        Console.WriteLine(
            "All architecture checks passed.");
    }

    private static async Task VerifyRollbackAsync(
        IUnitOfWork unitOfWork,
        string meterId,
        CancellationToken ct)
    {
        var originalAddress = await unitOfWork.Meters
            .Query()
            .Where(x => x.Id == meterId)
            .Select(x => x.Address)
            .SingleAsync(ct);

        var probeAddress =
            $"architecture-probe-{Guid.NewGuid():N}";

        try
        {
            await unitOfWork.ExecuteInTransactionAsync<int>(
                async token =>
                {
                    var meter = await unitOfWork.Meters
                        .FindAsync(
                            new object[] { meterId },
                            token);

                    if (meter is null)
                    {
                        throw new InvalidOperationException(
                            "Test meter not found.");
                    }

                    meter.Address = probeAddress;

                    await unitOfWork.SaveChangesAsync(token);

                    var savedAddress =
                        await unitOfWork.Meters.Query()
                            .Where(x => x.Id == meterId)
                            .Select(x => x.Address)
                            .SingleAsync(token);

                    if (savedAddress != probeAddress)
                    {
                        throw new InvalidOperationException(
                            "Transaction update failed.");
                    }

                    throw new RollbackProbeException();
                },
                ct);
        }
        catch (RollbackProbeException)
        {
        }

        var restoredAddress = await unitOfWork.Meters
            .Query()
            .Where(x => x.Id == meterId)
            .Select(x => x.Address)
            .SingleAsync(ct);

        if (restoredAddress != originalAddress)
        {
            throw new InvalidOperationException(
                "Transaction rollback verification failed.");
        }

        Console.WriteLine("Transaction rollback: PASSED");
    }

    private sealed class RollbackProbeException
        : Exception
    {
    }
}