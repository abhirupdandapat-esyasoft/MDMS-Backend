namespace MDMS.Api.Services.Interfaces;

public interface IReadService
{
    Task<object> ReadAsync(
        string resource,
        IQueryCollection parameters,
        string? id,
        CancellationToken ct = default);
}