using MDMS.Api.DTOs.Reports;

namespace MDMS.Api.Services.Interfaces;

public interface IReportService
{
    Task<ConsumptionReportResult> GenerateAsync(
        ConsumptionReportRequest request,
        CancellationToken ct = default);

    Task<byte[]> ExportAsync(
        ConsumptionReportRequest request,
        string format,
        CancellationToken ct = default);

    Task<byte[]> BillPdfAsync(
        string billId,
        CancellationToken ct = default);
}