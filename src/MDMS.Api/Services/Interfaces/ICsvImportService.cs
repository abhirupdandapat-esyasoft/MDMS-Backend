using MDMS.Api.DTOs.Imports;

namespace MDMS.Api.Services.Interfaces;

public interface ICsvImportService
{
    Task<CsvImportResult> ProcessAsync(
        string kind,
        string content,
        bool commit,
        CancellationToken ct = default);
}