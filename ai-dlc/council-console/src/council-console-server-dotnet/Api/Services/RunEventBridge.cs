using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Mapping;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;

namespace CouncilConsoleServer.Api.Services;

public sealed class RunEventBridge
{
    private readonly RunManager _runs;
    private readonly SseBroadcaster _sse;
    private readonly HashSet<string> _bridged = new();
    private readonly object _sync = new();

    public RunEventBridge(RunManager runs, SseBroadcaster sse)
    {
        _runs = runs;
        _sse = sse;
    }

    /// <summary>Start bridging a specific run's events. Idempotent per runId.</summary>
    public void Attach(string runId)
    {
        lock (_sync)
        {
            if (!_bridged.Add(runId)) return;
        }
        var run = _runs.GetRun(runId);
        if (run is null) return;

        var reader = run.Subscribe();
        var mapper = new InternalEventToApiEvent();
        long id = 0;
        string NextId() => Interlocked.Increment(ref id).ToString();

        _ = Task.Run(async () =>
        {
            try
            {
                await foreach (var msg in reader.ReadAllAsync())
                {
                    if (msg.Type == RunMessageType.Line
                        && msg.Speaker is not null && msg.Text is not null && msg.Ts is not null)
                    {
                        foreach (var ev in mapper.Map(msg.Ts, msg.Speaker, msg.Text, NextId))
                            _sse.Publish(runId, ev);
                    }
                    else if (msg.Type == RunMessageType.Done)
                    {
                        var outcome = run.Status switch
                        {
                            RunStatus.Decision   => ApiOutcome.Decision,
                            RunStatus.Rejection  => ApiOutcome.Rejection,
                            RunStatus.Escalation => ApiOutcome.Escalation,
                            _ => ApiOutcome.Cancelled
                        };
                        var t = msg.FinishedAt ?? DateTimeOffset.UtcNow.ToString("O");
                        _sse.Publish(runId, new OutcomeEvent(t, NextId(), outcome, $"run ended as {run.Status}"));
                        _sse.Publish(runId, new DoneEvent(t, NextId()));
                        _sse.Complete(runId);
                        break;
                    }
                }
            }
            finally { run.Unsubscribe(reader); }
        });
    }
}
