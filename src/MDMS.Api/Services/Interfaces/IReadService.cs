namespace MDMS.Api.Services.Interfaces;

public interface IReadService
{
    Task<object> ReadAsync(
        string resource,
        IQueryCollection parameters,
        string? id,
        CancellationToken ct = default);

    Task<byte[]> ExportCsvAsync(
    string resource,
    IQueryCollection parameters,
    CancellationToken ct = default);
    Task<byte[]> ExportAuditPdfAsync(
    IQueryCollection parameters,
    CancellationToken ct = default);
}

