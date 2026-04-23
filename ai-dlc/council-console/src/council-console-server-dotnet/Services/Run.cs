using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public sealed class Run
{
    private static readonly string[] DefaultSpeakers =
    [
        "Coordinator",
        "Product Analyst",
        "Architect",
        "QA Strategist"
    ];

    private readonly object _sync = new();
    private readonly List<LogLine> _lines = new();
    private readonly ConcurrentDictionary<ChannelReader<RunMessage>, Channel<RunMessage>> _subscribers = new();
    private volatile Process? _process;

    public string RunId { get; }
    public string Topic { get; }
    public string StartedAt { get; }
    public IReadOnlyList<string> Speakers { get; }

    public RunStatus Status { get; private set; } = RunStatus.Running;
    public string? FinishedAt { get; private set; }
    public string? TopicSlug { get; private set; }
    public string? LogDirPath { get; private set; }

    public Run(string runId, string topic, string[]? speakers = null)
    {
        RunId = runId;
        Topic = topic;
        StartedAt = DateTimeOffset.UtcNow.ToString("O");
        Speakers = (speakers is { Length: > 0 } ? speakers : DefaultSpeakers).ToArray();
    }

    public IReadOnlyList<LogLine> Lines
    {
        get
        {
            lock (_sync) return _lines.ToArray();
        }
    }

    public IReadOnlyList<string> GetSpeakers() => Speakers.ToArray();

    public void SetCouncilLogInfo(string topicSlug, string logDirPath)
    {
        TopicSlug = topicSlug;
        LogDirPath = logDirPath;
    }

    public void SetProcess(Process? process)
    {
        _process = process;
    }

    public bool KillProcess()
    {
        var process = _process;
        if (process == null || process.HasExited) return false;
        try
        {
            process.Kill(entireProcessTree: true);
            AppendLine("Coordinator", "[council] Session stopped by user");
            Finish(RunStatus.Error);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public ChannelReader<RunMessage> Subscribe()
    {
        var channel = Channel.CreateBounded<RunMessage>(new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
        var reader = channel.Reader;
        _subscribers[reader] = channel;
        return reader;
    }

    public void Unsubscribe(ChannelReader<RunMessage> reader)
    {
        if (_subscribers.TryRemove(reader, out var channel))
            channel.Writer.TryComplete();
    }

    public void AppendLine(string speaker, string text, bool? intermediate = null)
    {
        LogLine line;
        RunMessage message;
        List<Channel<RunMessage>> channels;

        lock (_sync)
        {
            var ts = DateTimeOffset.UtcNow.ToString("O");
            line = intermediate.HasValue
                ? new LogLine(ts, speaker, text, intermediate)
                : new LogLine(ts, speaker, text);
            _lines.Add(line);
            message = intermediate.HasValue
                ? new RunMessage(RunMessageType.Line, Ts: ts, Speaker: speaker, Text: text, Intermediate: intermediate)
                : new RunMessage(RunMessageType.Line, Ts: ts, Speaker: speaker, Text: text);
            channels = _subscribers.Values.ToList();
        }

        foreach (var ch in channels)
            ch.Writer.TryWrite(message);
    }

    public void Finish(RunStatus status)
    {
        RunMessage message;
        List<Channel<RunMessage>> channels;

        lock (_sync)
        {
            if (Status != RunStatus.Running)
                return;

            Status = status;
            FinishedAt = DateTimeOffset.UtcNow.ToString("O");
            message = new RunMessage(RunMessageType.Done, Status: Status, FinishedAt: FinishedAt);
            channels = _subscribers.Values.ToList();
        }

        foreach (var ch in channels)
            ch.Writer.TryWrite(message);
    }

    public RunMeta GetMeta() =>
        new(RunId, Topic, Status, StartedAt, FinishedAt);
}
