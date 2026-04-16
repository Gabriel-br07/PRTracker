using System.Collections.Concurrent;
using System.Threading.Channels;

namespace PRTracker.Api.Realtime;

public sealed class WorkspaceEventBroadcaster
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Channel<string>>> _channels = new();

    public ChannelReader<string> Subscribe(Guid workspaceId, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        var map = _channels.GetOrAdd(workspaceId, _ => new ConcurrentDictionary<Guid, Channel<string>>());
        map[id] = channel;

        ct.Register(() =>
        {
            if (_channels.TryGetValue(workspaceId, out var clients))
            {
                clients.TryRemove(id, out _);
                if (clients.IsEmpty)
                {
                    _channels.TryRemove(workspaceId, out _);
                }
            }

            channel.Writer.TryComplete();
        });

        return channel.Reader;
    }

    public void Publish(Guid workspaceId, string eventName, string jsonData)
    {
        if (!_channels.TryGetValue(workspaceId, out var clients))
        {
            return;
        }

        var payload = $"event: {eventName}\n" +
                      $"data: {jsonData}\n\n";

        foreach (var ch in clients.Values)
        {
            ch.Writer.TryWrite(payload);
        }
    }
}

