using System.Threading.Channels;

namespace VideoHub.Infrastructure.Services;

public class TranscodeQueue
{
    private readonly Channel<Guid> _channel;

    public TranscodeQueue(int capacity = 100)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        };
        _channel = Channel.CreateBounded<Guid>(options);
    }

    public async ValueTask EnqueueAsync(Guid videoId, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(videoId, cancellationToken);
    }

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
