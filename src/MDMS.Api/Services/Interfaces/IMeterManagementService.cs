using MDMS.Api.DTOs.Meters;

namespace MDMS.Api.Services.Interfaces;

public interface IMeterManagementService
{
    Task<MeterWriteResult> CreateAsync(
        CreateMeterRequest request,
        CancellationToken ct = default);

    Task<MeterWriteResult> UpdateAsync(
        string meterId,
        MeterDetailsRequest request,
        CancellationToken ct = default);

    Task<MeterWriteResult> SetStatusAsync(
        string meterId,
        MeterStatusRequest request,
        CancellationToken ct = default);
}