import { useEffect, useRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import {
  type LogLine,
  type SessionStatus,
  useSession,
  stopSession,
} from "../api";
import { useSessionStream } from "../useSessionStream";
import {
  parseCouncilState,
  type CouncilState,
  type VoteType,
} from "../parseCouncilState";

interface Props {
  sessionId: string;
}

const STATUS_COLORS: Record<SessionStatus, string> = {
  running: "#fc0",
  decision: "#4caf50",
  rejection: "#ff9800",
  escalation: "#42a5f5",
  completed: "#2196f3",
  error: "#f44336",
};

const VOTE_COLORS: Record<VoteType, string> = {
  APPROVE: "#4caf50",
  OBJECT: "#f44336",
  PROPOSE: "#ff9800",
  ABSTAIN: "#888",
  REJECT: "#e91e63",
};

function formatTs(iso: string) {
  const d = new Date(iso);
  const hms = d.toLocaleTimeString(undefined, {
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
  });
  const ms = String(d.getMilliseconds()).padStart(3, "0");
  return `${hms}.${ms}`;
}

function lineColor(text: string): string {
  if (text.startsWith("[council]")) return "#80cbc4";
  if (text.startsWith("[assistant]")) return "#ccc";
  if (text.startsWith("[tool_call]")) return "#90a4ae";
  if (text.startsWith("[tool_result]")) return "#78909c";
  if (text.startsWith("[result]")) return "#a5d6a7";
  if (text.startsWith("[error]") || text.startsWith("[stderr]"))
    return "#ef9a9a";
  return "#ccc";
}

function RoundProgress({ state }: { state: CouncilState }) {
  if (state.currentRound === 0 && state.rounds.length === 0) return null;

  const segments = Array.from({ length: state.maxRounds }, (_, i) => i + 1);

  return (
    <div
      style={{
        padding: "12px 20px",
        borderBottom: "1px solid #333",
        background: "#111827",
      }}
    >
      <div
        style={{
          fontSize: 11,
          color: "#888",
          marginBottom: 8,
          fontWeight: 600,
          textTransform: "uppercase",
          letterSpacing: "0.05em",
        }}
      >
        Deliberation Progress
      </div>

      {/* Round progress bar */}
      <div
        style={{
          display: "flex",
          gap: 4,
          marginBottom: 12,
        }}
      >
        {segments.map((n) => {
          const roundInfo = state.rounds.find((r) => r.round === n);
          const isActive = n === state.currentRound;
          const isCompleted = roundInfo && n < state.currentRound;
          const isPending = !roundInfo && n > state.currentRound;

          let bg = "#2a2a3e";
          if (isCompleted) bg = "#1b5e20";
          else if (isActive) bg = "#33415c";
          else if (isPending) bg = "#1a1a2e";

          return (
            <div
              key={n}
              style={{
                flex: 1,
                height: 6,
                borderRadius: 3,
                background: bg,
                border: isActive ? "1px solid #42a5f5" : "1px solid #333",
                transition: "background 0.3s",
              }}
            />
          );
        })}
      </div>

      <div style={{ fontSize: 11, color: "#aaa", marginBottom: 10 }}>
        Round {state.currentRound} of {state.maxRounds}
      </div>

      {/* Vote summaries per round */}
      {state.rounds.map((round) => (
        <div key={round.round} style={{ marginBottom: 8 }}>
          <div
            style={{
              fontSize: 11,
              color: "#888",
              fontWeight: 600,
              marginBottom: 4,
            }}
          >
            Round {round.round}
          </div>
          <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
            {round.votes.map((v) => (
              <span
                key={`${round.round}-${v.agent}`}
                style={{
                  display: "inline-flex",
                  alignItems: "center",
                  gap: 4,
                  fontSize: 11,
                  padding: "2px 8px",
                  borderRadius: 4,
                  background: "#1a1a2e",
                  border: `1px solid ${VOTE_COLORS[v.vote]}40`,
                }}
              >
                <span style={{ color: "#aaa" }}>{v.agent}:</span>
                <span
                  style={{
                    color: VOTE_COLORS[v.vote],
                    fontWeight: 600,
                  }}
                >
                  {v.vote}
                </span>
              </span>
            ))}
            {round.votes.length === 0 && (
              <span style={{ fontSize: 11, color: "#555" }}>
                Awaiting votes...
              </span>
            )}
          </div>
        </div>
      ))}
    </div>
  );
}

export default function SessionDetail({ sessionId }: Props) {
  const { data: session, isLoading } = useSession(sessionId);
  const isRunning = session?.status === "running";
  const stream = useSessionStream(sessionId, isRunning);
  const bottomRef = useRef<HTMLDivElement>(null);
  const queryClient = useQueryClient();
  const [actionPending, setActionPending] = useState(false);

  const lines: LogLine[] = isRunning
    ? stream.lines
    : (session?.lines ?? []);
  const status: SessionStatus = isRunning
    ? stream.done
      ? (stream.status as SessionStatus) ?? "error"
      : "running"
    : (session?.status ?? "error");

  const councilState = parseCouncilState(lines);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [lines.length]);

  if (isLoading)
    return <div style={{ padding: 24 }}>Loading session...</div>;
  if (!session)
    return (
      <div style={{ padding: 24, color: "#f44" }}>Session not found</div>
    );

  const topicFirstLine = session.topic.split("\n")[0];

  return (
    <div
      style={{ display: "flex", flexDirection: "column", height: "100%" }}
    >
      {/* Header */}
      <div
        style={{
          padding: "16px 20px",
          borderBottom: "1px solid #333",
          flexShrink: 0,
        }}
      >
        <div
          style={{
            display: "flex",
            justifyContent: "space-between",
            alignItems: "flex-start",
          }}
        >
          <div style={{ flex: 1, minWidth: 0 }}>
            <h2 style={{ margin: 0, fontSize: 16 }}>
              {topicFirstLine}
            </h2>
            <div
              style={{ fontSize: 12, color: "#888", marginTop: 4 }}
            >
              {session.issueIid != null && (
                <>Issue #{session.issueIid}: {session.issueTitle} &middot; </>
              )}
              Session: {session.sessionId} &middot; Status:{" "}
              <span
                style={{
                  color: STATUS_COLORS[status],
                  fontWeight: 600,
                }}
              >
                {status}
              </span>
              {session.finishedAt && (
                <>
                  {" "}
                  &middot; Finished:{" "}
                  {new Date(session.finishedAt).toLocaleTimeString()}
                </>
              )}
            </div>
          </div>
          {status === "running" && (
            <button
              disabled={actionPending}
              onClick={async () => {
                setActionPending(true);
                try {
                  await stopSession(sessionId);
                  queryClient.invalidateQueries({
                    queryKey: ["sessions"],
                  });
                  queryClient.invalidateQueries({
                    queryKey: ["session", sessionId],
                  });
                } catch (e) {
                  console.error("Stop failed:", e);
                } finally {
                  setActionPending(false);
                }
              }}
              style={{
                background: "#d32f2f",
                color: "#fff",
                border: "none",
                borderRadius: 4,
                padding: "6px 14px",
                fontSize: 12,
                fontWeight: 600,
                cursor: actionPending ? "not-allowed" : "pointer",
                opacity: actionPending ? 0.6 : 1,
                flexShrink: 0,
                marginLeft: 12,
              }}
            >
              Stop
            </button>
          )}
        </div>
      </div>

      {/* Council round progress + vote summary */}
      <RoundProgress state={councilState} />

      {/* Result summary banner */}
      {status !== "running" && session.resultSummary && (
        <div
          style={{
            padding: "10px 20px",
            background:
              status === "error"
                ? "#3a1111"
                : status === "rejection"
                  ? "#3a2a11"
                  : status === "escalation"
                    ? "#112233"
                    : status === "completed"
                      ? "#0d1f3c"
                      : "#113a11",
            borderBottom: `1px solid ${STATUS_COLORS[status]}33`,
            color:
              status === "error"
                ? "#f88"
                : status === "rejection"
                  ? "#ffcc80"
                  : status === "escalation"
                    ? "#90caf9"
                    : "#a5d6a7",
            fontFamily:
              "'JetBrains Mono', 'Fira Code', 'Cascadia Code', monospace",
            fontSize: 12,
            lineHeight: 1.5,
            whiteSpace: "pre-wrap",
            wordBreak: "break-all",
          }}
        >
          <strong
            style={{ color: STATUS_COLORS[status], marginRight: 6 }}
          >
            {status === "decision"
              ? "Decision:"
              : status === "rejection"
                ? "Rejection:"
                : status === "escalation"
                  ? "Escalation:"
                  : status === "completed"
                    ? "Completed:"
                    : "Error:"}
          </strong>
          {session.resultSummary.length > 500
            ? session.resultSummary.slice(0, 500) + "\u2026"
            : session.resultSummary}
        </div>
      )}

      {/* Log output */}
      <div
        style={{
          flex: 1,
          overflow: "auto",
          padding: "12px 20px",
          fontFamily:
            "'JetBrains Mono', 'Fira Code', 'Cascadia Code', monospace",
          fontSize: 12,
          lineHeight: 1.6,
          background: "#0d0d0d",
        }}
      >
        {lines.map((line, i) => (
          <div key={i} style={{ display: "flex", gap: 12 }}>
            <span
              style={{
                color: "#555",
                flexShrink: 0,
                userSelect: "none",
              }}
            >
              {formatTs(line.ts)}
            </span>
            <span
              style={{
                color: lineColor(line.text),
                whiteSpace: "pre-wrap",
                wordBreak: "break-all",
              }}
            >
              {line.text}
            </span>
          </div>
        ))}
        {isRunning && !stream.done && (
          <div style={{ color: "#fc0", marginTop: 8 }}>
            &#9679; streaming...
          </div>
        )}
        <div ref={bottomRef} />
      </div>
    </div>
  );
}
