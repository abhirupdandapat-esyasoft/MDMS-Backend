namespace MDMS.Api.Services.Interfaces;

public interface ICommandOutboxService
{
    Task<int> DispatchAsync(
        CancellationToken cancellationToken);
}
