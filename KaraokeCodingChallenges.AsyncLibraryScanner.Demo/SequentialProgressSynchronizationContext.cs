using System.Threading.Channels;

namespace KaraokeCodingChallenges.AsyncLibraryScanner.Demo;

internal sealed class SequentialProgressSynchronizationContext
    : SynchronizationContext
{
    private readonly Channel<(SendOrPostCallback Callback, object? State)>
        _queue = Channel.CreateUnbounded<(SendOrPostCallback, object?)>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

    public override void Post(
        SendOrPostCallback callback,
        object? state)
    {
        if (!_queue.Writer.TryWrite((callback, state)))
        {
            throw new InvalidOperationException(
                "The progress queue has already been completed.");
        }
    }

    public async Task ProcessCallbacksAsync()
    {
        await foreach (var item in _queue.Reader.ReadAllAsync())
        {
            item.Callback(item.State);
        }
    }

    public void Complete()
    {
        _queue.Writer.TryComplete();
    }
}
