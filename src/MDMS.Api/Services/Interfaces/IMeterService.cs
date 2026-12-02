using MDMS.Api.DTOs.Common;
using MDMS.Api.DTOs.Meters;

namespace MDMS.Api.Services.Interfaces;

public interface IMeterService
{
    Task<MeterDto> GetByIdAsync(
        string meterId,
        CancellationToken ct = default);

    Task<PaginatedResponse<MeterDto>> GetPageAsync(
        PageRequest request,
        CancellationToken ct = default);
}