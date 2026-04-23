using System.Collections.Concurrent;
using System.Threading.Channels;
using CouncilConsoleServer.Api.Dto;

namespace CouncilConsoleServer.Api.Services;

public sealed class SseBroadcaster
{
    private const int RingBufferSize = 500;

    private sealed class RunChannel
    {
        public readonly ConcurrentQueue<ApiLiveEvent> Ring = new();
        public readonly ConcurrentDictionary<Guid, Channel<ApiLiveEvent>> Subscribers = new();
    }

    public sealed class Subscription : IDisposable
    {
        public ChannelReader<ApiLiveEvent> Reader { get; }
        private readonly Action _onDispose;

        public Subscription(ChannelReader<ApiLiveEvent> reader, Action onDispose)
        {
            Reader = reader;
            _onDispose = onDispose;
        }

        public void Dispose() => _onDispose();
    }

    private readonly ConcurrentDictionary<string, RunChannel> _runs = new();

    private RunChannel GetOrCreate(string runId) =>
        _runs.GetOrAdd(runId, _ => new RunChannel());

    public void Publish(string runId, ApiLiveEvent ev)
    {
        var run = GetOrCreate(runId);
        run.Ring.Enqueue(ev);
        while (run.Ring.Count > RingBufferSize) run.Ring.TryDequeue(out _);
        foreach (var sub in run.Subscribers.Values)
            sub.Writer.TryWrite(ev);
    }

    public Subscription Subscribe(string runId, string? lastEventId, bool bufferBacklog)
    {
        var run = GetOrCreate(runId);
        var channel = Channel.CreateUnbounded<ApiLiveEvent>();
        var id = Guid.NewGuid();
        run.Subscribers[id] = channel;

        if (bufferBacklog && lastEventId is not null)
        {
            foreach (var ev in run.Ring.Where(e => IdAfter(e.Id, lastEventId)))
                channel.Writer.TryWrite(ev);
        }

        return new Subscription(channel.Reader, () =>
        {
            if (run.Subscribers.TryRemove(id, out var ch))
                ch.Writer.TryComplete();
        });
    }

    public void Complete(string runId)
    {
        if (_runs.TryGetValue(runId, out var run))
            foreach (var ch in run.Subscribers.Values)
                ch.Writer.TryComplete();
    }

    private static bool IdAfter(string candidate, string cursor)
    {
        if (long.TryParse(candidate, out var a) && long.TryParse(cursor, out var b))
            return a > b;
        return string.Compare(candidate, cursor, StringComparison.Ordinal) > 0;
    }
}
