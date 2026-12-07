using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.BackgroundServices;

public sealed class PasswordResetWorker : BackgroundService
{
    private readonly PasswordResetQueue _queue;

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<PasswordResetWorker> _logger;

    public PasswordResetWorker(
        PasswordResetQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<PasswordResetWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await foreach (
            var request in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var service = scope.ServiceProvider
                    .GetRequiredService<IPasswordResetService>();

                await service.SendResetLinkAsync(
                    request.Email,
                    request.UseRazorPages,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "Password reset processing failed: {ErrorType}",
                    ex.GetType().Name);
            }
        }
    }
}