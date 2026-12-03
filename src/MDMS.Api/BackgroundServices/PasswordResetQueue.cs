using System.Threading.Channels;

namespace MDMS.Api.BackgroundServices;

public sealed class PasswordResetQueue
{
    private readonly Channel<string> _channel =
        Channel.CreateBounded<string>(
            new BoundedChannelOptions(100)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            });

    public bool TryEnqueue(string email)
    {
        return _channel.Writer.TryWrite(email);
    }

    public IAsyncEnumerable<string> ReadAllAsync(
        CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}