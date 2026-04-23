using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public sealed class Session : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly object _sync = new();
    private readonly List<SessionLogLine> _lines = new();
    private readonly ConcurrentDictionary<ChannelReader<RunMessage>, Channel<RunMessage>> _subscribers = new();
    private readonly string _sessionsDir;
    private Timer? _flushTimer;
    private volatile Process? _process;

    public string SessionId { get; }
    public string Topic { get; }
    public string StartedAt { get; }
    public RunStatus Status { get; private set; } = RunStatus.Running;
    public string? FinishedAt { get; private set; }
    public string? ResultSummary { get; private set; }

    public IReadOnlyList<SessionLogLine> Lines
    {
        get { lock (_sync) return _lines.ToArray(); }
    }

    public Session(string sessionId, string topic, string sessionsDir)
    {
        SessionId = sessionId;
        Topic = topic;
        StartedAt = DateTimeOffset.UtcNow.ToString("O");
        _sessionsDir = sessionsDir;
    }

    public ChannelReader<RunMessage> Subscribe()
    {
        var channel = Channel.CreateBounded<RunMessage>(
            new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });
        _subscribers[channel.Reader] = channel;
        return channel.Reader;
    }

    public void Unsubscribe(ChannelReader<RunMessage> reader)
    {
        if (_subscribers.TryRemove(reader, out var ch))
            ch.Writer.TryComplete();
    }

    public void SetProcess(Process? process) { _process = process; }

    public bool KillProcess()
    {
        var process = _process;
        if (process == null || process.HasExited) return false;
        try
        {
            process.Kill(entireProcessTree: true);
            AppendLine("[council] Session stopped by user");
            Finish(RunStatus.Error, "Stopped by user");
            return true;
        }
        catch { return false; }
    }

    public void AppendLine(string text)
    {
        SessionLogLine line;
        RunMessage message;
        List<Channel<RunMessage>> channels;

        lock (_sync)
        {
            var ts = DateTimeOffset.UtcNow.ToString("O");
            line = new SessionLogLine(ts, text);
            _lines.Add(line);
            message = new RunMessage(RunMessageType.Line, Ts: ts, Text: text);
            channels = _subscribers.Values.ToList();
        }

        foreach (var ch in channels)
            ch.Writer.TryWrite(message);

        ScheduleFlush();
    }

    public void Finish(RunStatus status, string? summary = null)
    {
        RunMessage message;
        List<Channel<RunMessage>> channels;

        lock (_sync)
        {
            if (Status != RunStatus.Running) return; // idempotent
            Status = status;
            FinishedAt = DateTimeOffset.UtcNow.ToString("O");
            ResultSummary = summary;
            message = new RunMessage(RunMessageType.Done, Status: status, FinishedAt: FinishedAt);
            channels = _subscribers.Values.ToList();
        }

        foreach (var ch in channels)
        {
            ch.Writer.TryWrite(message);
            ch.Writer.TryComplete();
        }

        FlushToDisk(); // immediate, unconditional
    }

    public SessionMeta ToMeta() =>
        new(SessionId, Topic, Status, StartedAt, FinishedAt, Lines.Count);

    public SessionData ToData() =>
        new(SessionId, Topic, Status, StartedAt, FinishedAt, ResultSummary, Lines.ToArray(), null);

    private void ScheduleFlush()
    {
        _flushTimer?.Dispose();
        _flushTimer = new Timer(_ => FlushToDisk(), null,
            TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
    }

    private void FlushToDisk()
    {
        try
        {
            Directory.CreateDirectory(_sessionsDir);
            var path = Path.Combine(_sessionsDir, $"{SessionId}.json");
            var temp = path + ".tmp";
            var json = JsonSerializer.Serialize(ToData(), JsonOptions);
            File.WriteAllText(temp, json);
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[session] Flush failed for {SessionId}: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _flushTimer?.Dispose();
        _process?.Dispose();
    }
}
