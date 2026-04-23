namespace CouncilConsoleServer.Api.Dto;

public enum ApiOutcome
{
    /// <summary>Terminal: reached a decision.</summary>
    Decision,
    /// <summary>Terminal: rejected as ambiguous.</summary>
    Rejection,
    /// <summary>Terminal: escalated without consensus.</summary>
    Escalation,
    /// <summary>Transient sentinel: not yet terminal. All other values are terminal.</summary>
    Running,
    /// <summary>Terminal: cancelled or errored by operator or system.</summary>
    Cancelled,
    /// <summary>Terminal: run completed without producing a discrete outcome artefact.</summary>
    // scaffold OutcomeEnum must be extended to include "completed" — handled in Batch 5.
    Completed
}

public enum ApiClaudeModel
{
    SonnetFour5,   // serialised as "sonnet-4.5"
    OpusFour1,     // serialised as "opus-4.1"
    HaikuFour5     // serialised as "haiku-4.5"
}

public enum ApiRoundState { Pending, Active, Done }

public sealed record ApiRound(
    int N,
    ApiRoundState State,
    string Label,
    string? Outcome = null);

public record ApiRunSummary(
    string Id,
    string Topic,
    string ModelId,
    string ModelName,
    IReadOnlyList<string> Agents,
    ApiOutcome Outcome,
    int Rounds,
    long? DurationMs,
    string StartedAt,
    ApiClaudeModel ClaudeModel,
    int Artifacts,
    string Author = "local");

public sealed record ApiRun(
    string Id,
    string Topic,
    string ModelId,
    string ModelName,
    IReadOnlyList<string> Agents,
    ApiOutcome Outcome,
    int Rounds,
    long? DurationMs,
    string StartedAt,
    ApiClaudeModel ClaudeModel,
    int Artifacts,
    IReadOnlyList<ApiRound> RoundsDetail,
    string? ActiveSpeaker,
    string? EndedAt,
    string Author = "local")
    : ApiRunSummary(Id, Topic, ModelId, ModelName, Agents, Outcome, Rounds,
                    DurationMs, StartedAt, ClaudeModel, Artifacts, Author);
