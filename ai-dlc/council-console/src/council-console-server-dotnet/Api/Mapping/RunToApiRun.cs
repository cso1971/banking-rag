using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;

namespace CouncilConsoleServer.Api.Mapping;

public static class RunToApiRun
{
    public static ApiClaudeModel BridgeClaudeModel(string internalId)
    {
        var s = (internalId ?? "").ToLowerInvariant();
        return s switch
        {
            "claude-sonnet-4-6" or "sonnet" or "sonnet-4.5" => ApiClaudeModel.SonnetFour5,
            "claude-opus-4-6"   or "opus"   or "opus-4.1"   => ApiClaudeModel.OpusFour1,
            "claude-haiku-4-5-20251001" or "haiku" or "haiku-4.5" => ApiClaudeModel.HaikuFour5,
            _ => ApiClaudeModel.SonnetFour5
        };
    }

    public static ApiOutcome BridgeOutcome(RunStatus status) => status switch
    {
        RunStatus.Running    => ApiOutcome.Running,
        RunStatus.Decision   => ApiOutcome.Decision,
        RunStatus.Rejection  => ApiOutcome.Rejection,
        RunStatus.Escalation => ApiOutcome.Escalation,
        RunStatus.Completed  => ApiOutcome.Completed,
        RunStatus.Error      => ApiOutcome.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status,
                "Unhandled RunStatus value — add a mapping in BridgeOutcome.")
    };

    public static ApiRunSummary ToSummary(
        Run run, string modelId, string modelName,
        string claudeModelInternal, int rounds, int artifacts)
    {
        long? durationMs = null;
        if (run.Status != RunStatus.Running && run.FinishedAt is not null
            && DateTimeOffset.TryParse(run.StartedAt, System.Globalization.CultureInfo.InvariantCulture,
                                       System.Globalization.DateTimeStyles.RoundtripKind, out var s)
            && DateTimeOffset.TryParse(run.FinishedAt, System.Globalization.CultureInfo.InvariantCulture,
                                       System.Globalization.DateTimeStyles.RoundtripKind, out var e))
            durationMs = (long)(e - s).TotalMilliseconds;

        return new ApiRunSummary(
            Id: run.RunId,
            Topic: run.Topic,
            ModelId: modelId,
            ModelName: modelName,
            Agents: run.Speakers.ToArray(),
            Outcome: BridgeOutcome(run.Status),
            Rounds: rounds,
            DurationMs: durationMs,
            StartedAt: run.StartedAt,
            ClaudeModel: BridgeClaudeModel(claudeModelInternal),
            Artifacts: artifacts);
    }
}
