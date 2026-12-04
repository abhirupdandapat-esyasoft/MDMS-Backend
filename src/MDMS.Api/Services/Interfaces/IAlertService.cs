namespace MDMS.Api.Services.Interfaces;

public interface IAlertService
{
    Task ResolveAsync(
        string id,
        CancellationToken ct = default);
}