using System.Threading.Channels;

namespace MDMS.Api.BackgroundServices;

public sealed record PasswordResetJob(string Email, bool UseRazorPages);

public sealed class PasswordResetQueue
{
    private readonly Channel<PasswordResetJob> _channel =
        Channel.CreateBounded<PasswordResetJob>(
            new BoundedChannelOptions(100)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            });

    public bool TryEnqueue(string email, bool useRazorPages)
    {
        return _channel.Writer.TryWrite(new PasswordResetJob(email, useRazorPages));
    }

    public IAsyncEnumerable<PasswordResetJob> ReadAllAsync(
        CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}