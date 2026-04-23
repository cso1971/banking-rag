using System.Collections.Concurrent;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public sealed class RunManager
{
    public const int MaxRuns = 50;

    private readonly ConcurrentDictionary<string, Run> _runs = new();

    public Run CreateRun(string topic, string[]? speakers = null)
    {
        var runId = Guid.NewGuid().ToString();
        var run = new Run(runId, topic, speakers);
        _runs[runId] = run;

        if (_runs.Count > MaxRuns)
        {
            var oldest = _runs.Values.MinBy(r => r.StartedAt);
            if (oldest is not null)
                _runs.TryRemove(oldest.RunId, out _);
        }

        return run;
    }

    public Run? GetRun(string runId) => _runs.GetValueOrDefault(runId);

    public IReadOnlyList<RunMeta> ListRuns() =>
        _runs.Values
            .Select(r => r.GetMeta())
            .OrderByDescending(m => m.StartedAt)
            .ToArray();
}
