using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Mapping;
using CouncilConsoleServer.Api.Validation;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;

namespace CouncilConsoleServer.Api.Services;

public sealed class RunQueryService
{
    private readonly RunManager _runs;
    private readonly SessionManager _sessions;
    private readonly ModelCatalogService _models;

    public RunQueryService(RunManager runs, SessionManager sessions, ModelCatalogService models)
    {
        _runs = runs;
        _sessions = sessions;
        _models = models;
    }

    public sealed record ListFilter(string? Outcome, string? ModelId, string? Q);

    public ApiPagedResult<ApiRunSummary> List(ListFilter? filter, int limit, string? cursor)
    {
        if (limit <= 0 || limit > 200) limit = 50;

        // merge in-memory + on-disk; SessionManager.ListSessions() already does this
        var sessions = _sessions.ListSessions();
        IEnumerable<ApiRunSummary> projected = sessions.Select(ProjectFromSession);

        if (filter is not null)
        {
            if (!string.IsNullOrEmpty(filter.Outcome))
                projected = projected.Where(r => EnumStringOf(r.Outcome) == filter.Outcome);
            if (!string.IsNullOrEmpty(filter.ModelId))
                projected = projected.Where(r => r.ModelId == filter.ModelId);
            if (!string.IsNullOrEmpty(filter.Q))
                projected = projected.Where(r =>
                    r.Topic.Contains(filter.Q, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = projected.OrderByDescending(r => r.StartedAt, StringComparer.Ordinal)
                               .ThenByDescending(r => r.Id, StringComparer.Ordinal)
                               .ToList();

        int skip = 0;
        if (cursor is not null && CursorEncoder.TryDecode(cursor, out var c))
        {
            skip = ordered.FindIndex(r => r.StartedAt == c.StartedAt && r.Id == c.RunId) + 1;
            if (skip < 0) skip = 0;
        }

        var page = ordered.Skip(skip).Take(limit).ToList();
        string? nextCursor = null;
        if (page.Count == limit && skip + limit < ordered.Count)
        {
            var last = page[^1];
            nextCursor = CursorEncoder.Encode(last.StartedAt, last.Id);
        }
        return new ApiPagedResult<ApiRunSummary>(page, nextCursor);
    }

    public IReadOnlyList<ApiRunSummary> ListActive()
    {
        var active = new List<ApiRunSummary>();
        foreach (var meta in _runs.ListRuns())
        {
            var run = _runs.GetRun(meta.RunId);
            if (run is null || run.Status != RunStatus.Running) continue;
            active.Add(RunToApiRun.ToSummary(
                run,
                modelId: "",  // unknown until start wires it in
                modelName: "",
                claudeModelInternal: "",
                rounds: 0,
                artifacts: 0));
        }
        return active;
    }

    public ApiRun? Get(string id)
    {
        var session = _sessions.GetSessionFull(id);
        if (session is null) return null;

        // reuse in-memory run if present for active speaker / rounds detail
        var run = _runs.GetRun(id);
        var rounds = 0;
        var artifacts = 0;
        string? activeSpeaker = null;
        if (run is not null)
            activeSpeaker = run.Lines.LastOrDefault()?.Speaker;

        var summary = new ApiRunSummary(
            Id: session.SessionId,
            Topic: session.Topic,
            ModelId: "",
            ModelName: "",
            Agents: run?.Speakers.ToArray() ?? Array.Empty<string>(),
            Outcome: RunToApiRun.BridgeOutcome(session.Status),
            Rounds: rounds,
            DurationMs: null,
            StartedAt: session.StartedAt,
            ClaudeModel: ApiClaudeModel.SonnetFour5,
            Artifacts: artifacts);

        return new ApiRun(
            summary.Id, summary.Topic, summary.ModelId, summary.ModelName,
            summary.Agents, summary.Outcome, summary.Rounds, summary.DurationMs,
            summary.StartedAt, summary.ClaudeModel, summary.Artifacts,
            RoundsDetail: new List<ApiRound>(),
            ActiveSpeaker: activeSpeaker,
            EndedAt: session.FinishedAt);
    }

    public bool Cancel(string id)
    {
        var run = _runs.GetRun(id);
        if (run is null) return false;
        return run.KillProcess();
    }

    private ApiRunSummary ProjectFromSession(SessionMeta s) =>
        new(
            Id: s.SessionId,
            Topic: s.Topic,
            ModelId: "",
            ModelName: "",
            Agents: Array.Empty<string>(),
            Outcome: RunToApiRun.BridgeOutcome(s.Status),
            Rounds: 0,
            DurationMs: null,
            StartedAt: s.StartedAt,
            ClaudeModel: ApiClaudeModel.SonnetFour5,
            Artifacts: 0);

    private static string EnumStringOf(ApiOutcome o) => o switch
    {
        ApiOutcome.Decision   => "decision",
        ApiOutcome.Rejection  => "rejection",
        ApiOutcome.Escalation => "escalation",
        ApiOutcome.Running    => "running",
        ApiOutcome.Cancelled  => "cancelled",
        _ => ""
    };
}
