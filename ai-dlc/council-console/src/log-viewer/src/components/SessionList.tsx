import { type SessionMeta, type SessionStatus, useSessions } from "../api";

interface Props {
  selectedId: string | null;
  onSelect: (id: string) => void;
}

const STATUS_CONFIG: Record<
  SessionStatus,
  { badge: string; label: string; color: string }
> = {
  running: { badge: "\u25CF", label: "Running", color: "#fc0" },
  decision: { badge: "\u2714", label: "Decision", color: "#4caf50" },
  rejection: { badge: "\u2716", label: "Rejected", color: "#ff9800" },
  escalation: { badge: "\u21C6", label: "Escalated", color: "#42a5f5" },
  completed: { badge: "\u2714", label: "Completed", color: "#2196f3" },
  error: { badge: "\u2718", label: "Error", color: "#f44336" },
};

function statusBadge(status: SessionStatus) {
  const cfg = STATUS_CONFIG[status] ?? STATUS_CONFIG.error;
  return (
    <span
      style={{
        display: "inline-flex",
        alignItems: "center",
        gap: 4,
        fontSize: 11,
        fontWeight: 600,
        color: cfg.color,
      }}
    >
      <span style={{ fontSize: 10 }}>{cfg.badge}</span>
      {cfg.label}
    </span>
  );
}

function formatTime(iso: string) {
  return new Date(iso).toLocaleTimeString();
}

function truncateTopic(topic: string, max = 80) {
  const first = topic.split("\n")[0];
  return first.length > max ? first.slice(0, max) + "\u2026" : first;
}

export default function SessionList({ selectedId, onSelect }: Props) {
  const { data: sessions, isLoading, error } = useSessions();

  if (isLoading) return <div style={{ padding: 16 }}>Loading...</div>;
  if (error)
    return (
      <div style={{ padding: 16, color: "#f44" }}>Error loading sessions</div>
    );
  if (!sessions || sessions.length === 0)
    return (
      <div style={{ padding: 16, color: "#888" }}>No sessions yet</div>
    );

  return (
    <div>
      {sessions.map((s: SessionMeta) => (
        <div
          key={s.sessionId}
          onClick={() => onSelect(s.sessionId)}
          style={{
            padding: "10px 14px",
            cursor: "pointer",
            borderBottom: "1px solid #333",
            background:
              s.sessionId === selectedId ? "#2a2a3e" : "transparent",
          }}
        >
          <div
            style={{
              display: "flex",
              justifyContent: "space-between",
              alignItems: "center",
            }}
          >
            <span style={{ fontWeight: 600, fontSize: 13 }}>
              {s.issueIid ? `Issue #${s.issueIid}` : s.sessionId.slice(-8)}
            </span>
            <span style={{ fontSize: 11, color: "#888" }}>
              {formatTime(s.startedAt)}
            </span>
          </div>
          <div
            style={{
              fontSize: 12,
              color: "#aaa",
              marginTop: 4,
              overflow: "hidden",
              textOverflow: "ellipsis",
              whiteSpace: "nowrap",
            }}
          >
            {truncateTopic(s.topic)}
          </div>
          <div
            style={{
              display: "flex",
              justifyContent: "space-between",
              alignItems: "center",
              marginTop: 4,
            }}
          >
            {statusBadge(s.status)}
            <span style={{ fontSize: 11, color: "#666" }}>
              {s.lineCount ?? 0} lines
            </span>
          </div>
        </div>
      ))}
    </div>
  );
}
