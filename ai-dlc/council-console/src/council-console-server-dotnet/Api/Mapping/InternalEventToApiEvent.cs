using System.Text.RegularExpressions;
using CouncilConsoleServer.Api.Dto;

namespace CouncilConsoleServer.Api.Mapping;

public sealed class InternalEventToApiEvent
{
    private static readonly Regex RxRound = new(@"^Round\s+(\d+)\s*[—-]\s*(.+)$", RegexOptions.Compiled);
    private static readonly Regex RxCouncil = new(@"^(?:\[step\])?\[council\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex RxToolCall = new(@"^\[tool_call\]\s*(\S+)\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex RxStep = new(@"^\[step\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex RxResult = new(@"^\[result\]\s*", RegexOptions.Compiled);
    // Extract the first "name":"<value>" from the JSON blob of a tool_call Agent payload.
    private static readonly Regex RxAgentTeammate = new("\"name\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);

    private string? _lastSpeakerId;
    private int _lastRoundN;
    // When a Coordinator Agent() tool call spawns a teammate, route the subsequent
    // [result] line(s) as messages from that teammate — Claude Code's Agent tool
    // returns the subagent's entire output as the tool result, not as streamed events.
    private string? _pendingTeammateSlug;

    public IEnumerable<ApiLiveEvent> Map(string t, string agent, string line, Func<string> nextId)
    {
        var agentId = Slug(agent);
        var emitted = new List<ApiLiveEvent>();

        // R1: round
        var mRound = RxRound.Match(line);
        if (mRound.Success)
        {
            _pendingTeammateSlug = null;
            var n = int.Parse(mRound.Groups[1].Value);
            var label = mRound.Groups[2].Value.Trim();
            if (_lastRoundN > 0 && _lastRoundN < n)
            {
                emitted.Add(new RoundEvent(t, nextId(), _lastRoundN, ApiRoundState.Done, $"Round {_lastRoundN}"));
            }
            _lastRoundN = n;
            emitted.Add(new RoundEvent(t, nextId(), n, ApiRoundState.Active, label));
            return emitted;
        }

        // R4: result — when a teammate was just spawned, route the result back to them;
        // otherwise ignore (file reads, bash outputs, etc. don't need to surface).
        if (RxResult.IsMatch(line))
        {
            if (_pendingTeammateSlug is not null)
            {
                var resultText = RxResult.Replace(line, "").TrimEnd();
                if (!string.IsNullOrWhiteSpace(resultText))
                {
                    MaybeEmitSpeaker(emitted, _pendingTeammateSlug, t, nextId);
                    emitted.Add(new MessageEvent(t, nextId(), _pendingTeammateSlug, resultText));
                }
            }
            return emitted;
        }

        // Any non-result line ends the teammate-result routing window.
        _pendingTeammateSlug = null;

        // R2: council message
        var mCouncil = RxCouncil.Match(line);
        if (mCouncil.Success)
        {
            MaybeEmitSpeaker(emitted, agentId, t, nextId);
            emitted.Add(new MessageEvent(t, nextId(), agentId, mCouncil.Groups[1].Value.Trim()));
            return emitted;
        }

        // R3: tool call — special-case Agent() to surface the teammate as a speaker.
        var mTool = RxToolCall.Match(line);
        if (mTool.Success)
        {
            var tool = mTool.Groups[1].Value;
            var target = mTool.Groups[2].Value.Trim();

            if (string.Equals(tool, "Agent", StringComparison.OrdinalIgnoreCase))
            {
                var mName = RxAgentTeammate.Match(target);
                if (mName.Success)
                {
                    var teammateName = mName.Groups[1].Value;
                    var teammateSlug = Slug(teammateName);

                    // Coordinator panel sees the dispatch
                    MaybeEmitSpeaker(emitted, agentId, t, nextId);
                    emitted.Add(new ToolEvent(t, nextId(), agentId, ApiToolKind.Exec, $"Agent → {teammateName}"));

                    // Teammate panel gets a visible "spawned" anchor + is armed to receive the result
                    MaybeEmitSpeaker(emitted, teammateSlug, t, nextId);
                    emitted.Add(new StatusEvent(t, nextId(), teammateSlug, $"spawned by {agent}"));
                    _pendingTeammateSlug = teammateSlug;
                    return emitted;
                }
            }

            var kind = tool.ToLowerInvariant() switch
            {
                "read" or "glob" or "grep"  => ApiToolKind.Read,
                "write" or "edit"           => ApiToolKind.Write,
                "bash"                      => ApiToolKind.Exec,
                _                           => ApiToolKind.Exec
            };
            MaybeEmitSpeaker(emitted, agentId, t, nextId);
            emitted.Add(new ToolEvent(t, nextId(), agentId, kind, target));
            return emitted;
        }

        // R5: status
        var mStep = RxStep.Match(line);
        if (mStep.Success)
        {
            MaybeEmitSpeaker(emitted, agentId, t, nextId);
            emitted.Add(new StatusEvent(t, nextId(), agentId, mStep.Groups[1].Value.Trim()));
            return emitted;
        }

        // R6: thought (other non-empty)
        if (!string.IsNullOrWhiteSpace(line))
        {
            MaybeEmitSpeaker(emitted, agentId, t, nextId);
            emitted.Add(new ThoughtEvent(t, nextId(), agentId, line));
        }
        return emitted;
    }

    private void MaybeEmitSpeaker(List<ApiLiveEvent> bag, string agentId, string t, Func<string> nextId)
    {
        if (_lastSpeakerId == agentId) return;
        var hadPrevious = _lastSpeakerId is not null;
        _lastSpeakerId = agentId;
        if (hadPrevious)
            bag.Add(new SpeakerEvent(t, nextId(), agentId));
    }

    private static string Slug(string s)
    {
        var chars = s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-');
        var slug = new string(chars.ToArray());
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Trim('-');
    }
}
