using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Extensions;
using MDMS.Api.DTOs.Common;
using MDMS.Api.DTOs.Meters;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public class MeterService : IMeterService
{
    private readonly IUnitOfWork _unitOfWork;

    public MeterService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<MeterDto> GetByIdAsync(
        string meterId,
        CancellationToken ct = default)
    {
        var meter = await _unitOfWork.Meters
            .QueryWithDetails()
            .FirstOrDefaultAsync(
                x => x.Id == meterId,
                ct);

        if (meter is null)
        {
            throw new NotFoundException(
                $"Meter '{meterId}' was not found.");
        }

        return MapToDto(meter);
    }

    public async Task<PaginatedResponse<MeterDto>>
        GetPageAsync(
            PageRequest request,
            CancellationToken ct = default)
    {
        var query = _unitOfWork.Meters
            .QueryWithDetails()
            .OrderBy(x => x.Id);

        return await query.ToPaginatedResponseAsync(
            request,
            MapToDto,
            ct);
    }

    private static MeterDto MapToDto(Meter meter)
    {
        return new MeterDto(
            Id: meter.Id,
            OwnerId: meter.OwnerId,
            OwnerName: meter.Owner.Name,
            ZoneId: meter.ZoneId,
            ZoneName: meter.Zone.Name,
            Address: meter.Address,
            Status: meter.IsActive
                ? "Active"
                : "Deactivated",
            InstalledDate: DateOnly.FromDateTime(
                meter.InstalledAt.AddMinutes(330)),
            TariffCategory: meter.TariffCategory,
            TariffRate: meter.TariffRate,
            LastReading: meter.LastReading,
            LastSynced: meter.LastReadingAt
        );
    }
}