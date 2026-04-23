using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Configuration;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public sealed class SessionManager
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly RunManager _runManager;
    private readonly string _sessionsDir;

    public SessionManager(RunManager runManager, ServerOptions options)
    {
        _runManager = runManager;
        _sessionsDir = options.SessionsDir;
    }

    public IReadOnlyList<SessionMeta> ListSessions()
    {
        var seen = new HashSet<string>();
        var results = new List<SessionMeta>();

        // 1. Active in-memory runs
        foreach (var run in _runManager.ListRuns()
                     .Select(m => _runManager.GetRun(m.RunId))
                     .OfType<Run>())
        {
            seen.Add(run.RunId);
            results.Add(new SessionMeta(
                run.RunId, run.Topic, run.Status,
                run.StartedAt, run.FinishedAt, run.Lines.Count));
        }

        // 2. Disk sessions
        if (Directory.Exists(_sessionsDir))
        {
            foreach (var file in Directory.GetFiles(_sessionsDir, "*.json"))
            {
                var sessionId = Path.GetFileNameWithoutExtension(file);
                if (seen.Contains(sessionId)) continue;
                try
                {
                    var json = File.ReadAllText(file);
                    var data = JsonSerializer.Deserialize<SessionData>(json, JsonOpts);
                    if (data is null) continue;
                    results.Add(new SessionMeta(
                        data.SessionId, data.Topic, data.Status,
                        data.StartedAt, data.FinishedAt, data.LineCount ?? 0));
                }
                catch
                {
                    Console.Error.WriteLine($"[session-manager] Skipping corrupt session file: {file}");
                }
            }
        }

        results.Sort((a, b) => string.Compare(
            b.StartedAt, a.StartedAt, StringComparison.Ordinal));
        return results.AsReadOnly();
    }

    public SessionFull? GetSessionFull(string id)
    {
        // Check in-memory first
        var run = _runManager.GetRun(id);
        if (run is not null)
        {
            return new SessionFull(
                run.RunId, run.Topic, run.Status,
                run.StartedAt, run.FinishedAt,
                run.Lines);
        }

        // Try disk
        var path = Path.Combine(_sessionsDir, $"{id}.json");
        if (!File.Exists(path)) return null;

        try
        {
            var json = File.ReadAllText(path);
            var data = JsonSerializer.Deserialize<SessionData>(json, JsonOpts);
            if (data is null) return null;

            // Map SessionData.Lines (SessionLogLine[]) to LogLine[]
            // SessionData uses SessionLogLine {ts, text}; SessionFull uses LogLine {ts, speaker, text}
            // Use empty speaker string for disk sessions (speaker info not preserved in SessionLogLine)
            var lines = (data.Lines ?? Array.Empty<SessionLogLine>())
                .Select(l => new LogLine(l.Ts, string.Empty, l.Text))
                .ToArray();

            return new SessionFull(
                data.SessionId, data.Topic, data.Status,
                data.StartedAt, data.FinishedAt, lines);
        }
        catch
        {
            Console.Error.WriteLine($"[session-manager] Failed to read session file: {path}");
            return null;
        }
    }
}
