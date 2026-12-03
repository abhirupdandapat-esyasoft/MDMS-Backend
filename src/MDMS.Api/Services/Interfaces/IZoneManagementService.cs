using MDMS.Api.DTOs.Zones;

namespace MDMS.Api.Services.Interfaces;

public interface IZoneManagementService
{
    Task<ZoneWriteResult> CreateAsync(
        CreateZoneRequest request,
        CancellationToken ct = default);

    Task<ZoneWriteResult> UpdateAsync(
        string zoneId,
        ZoneDetailsRequest request,
        CancellationToken ct = default);

    Task<ZoneWriteResult> SetStatusAsync(
        string zoneId,
        ZoneStatusRequest request,
        CancellationToken ct = default);
}