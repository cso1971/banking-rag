import { useState, useEffect, useLayoutEffect } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { clearActiveRun, loadActiveRun, saveActiveRun } from "../activeRunSession";
import { startCouncil, getRunResult, type RunResult, type ClaudeModelId } from "../api";
import { useRunStream, DEFAULT_SPEAKERS } from "../useRunStream";
import { ConsolePanel } from "../components/ConsolePanel";

const SPEAKER_PALETTE = [
  "#a371f7",
  "#58a6ff",
  "#3fb950",
  "#d4a72c",
  "#f85149",
  "#79c0ff",
  "#d2a8ff",
  "#7ee787",
];

function getAccentColor(index: number): string {
  return SPEAKER_PALETTE[index % SPEAKER_PALETTE.length];
}

const LAYOUT: React.CSSProperties = {
  display: "flex",
  flexDirection: "column",
  height: "100vh",
  background: "#1a1a2e",
  color: "#eee",
  fontFamily: "-apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif",
};

const HEADER: React.CSSProperties = {
  padding: "16px 24px",
  borderBottom: "1px solid #333",
  background: "#16213e",
  flexShrink: 0,
};

const FORM_ROW: React.CSSProperties = {
  display: "flex",
  gap: 12,
  alignItems: "center",
  flexWrap: "wrap",
  marginBottom: 12,
};

const INPUT_STYLE: React.CSSProperties = {
  padding: "8px 12px",
  borderRadius: 6,
  border: "1px solid #333",
  background: "#0d1117",
  color: "#eee",
  fontSize: 14,
  minWidth: 280,
};

const TEXTAREA_STYLE: React.CSSProperties = {
  ...INPUT_STYLE,
  flex: 1,
  minWidth: 200,
  minHeight: "80px",
  resize: "vertical",
  fontFamily: "inherit",
  lineHeight: 1.5,
};

const SELECT_STYLE: React.CSSProperties = {
  ...INPUT_STYLE,
  minWidth: 200,
  maxWidth: 320,
  cursor: "pointer",
};

const BUTTON: React.CSSProperties = {
  padding: "8px 20px",
  borderRadius: 6,
  border: "none",
  background: "#238636",
  color: "#fff",
  fontWeight: 600,
  cursor: "pointer",
  fontSize: 14,
};

const BUTTON_DISABLED: React.CSSProperties = {
  ...BUTTON,
  background: "#333",
  cursor: "not-allowed",
  opacity: 0.7,
};

const STATUS_BADGE: Record<string, React.CSSProperties> = {
  running: { color: "#d4a72c", fontWeight: 600 },
  decision: { color: "#3fb950" },
  rejection: { color: "#f85149" },
  escalation: { color: "#58a6ff" },
  completed: { color: "#8b949e" },
  error: { color: "#f85149" },
};

const GRID_STYLE: React.CSSProperties = {
  flex: 1,
  display: "grid",
  gridTemplateColumns: "1fr 1fr",
  gridTemplateRows: "1fr 1fr",
  gap: 12,
  padding: 12,
  minHeight: 0,
};

const NAV_STYLE: React.CSSProperties = {
  display: "flex",
  gap: "12px",
  marginBottom: "12px",
};

const NAV_LINK: React.CSSProperties = {
  padding: "6px 12px",
  borderRadius: 4,
  background: "#0d1117",
  color: "#58a6ff",
  textDecoration: "none",
  fontSize: 14,
  border: "1px solid #30363d",
};

export default function Console() {
  const navigate = useNavigate();
  const [, setSearchParams] = useSearchParams();

  const [topic, setTopic] = useState("");
  const [configPath, setConfigPath] = useState("");
  const [claudeModel, setClaudeModel] = useState<"" | ClaudeModelId>("");
  const [runId, setRunId] = useState<string | null>(null);
  const [topicDisplay, setTopicDisplay] = useState("");
  const [speakers, setSpeakers] = useState<string[]>(() => [...DEFAULT_SPEAKERS]);
  const [starting, setStarting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const { linesBySpeaker, done, status } = useRunStream(runId);

  /** Ripristina runId / topic / topicDisplay da URL (?runId=) o sessionStorage dopo navigazione. */
  useLayoutEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const urlRunId = params.get("runId")?.trim();
    const stored = loadActiveRun();

    if (urlRunId) {
      setRunId(urlRunId);
      if (stored?.runId === urlRunId) {
        setTopicDisplay(stored.topicDisplay);
        if (stored.speakers?.length) setSpeakers(stored.speakers);
      }
      return;
    }
    if (stored?.runId) {
      setRunId(stored.runId);
      setTopicDisplay(stored.topicDisplay);
      if (stored.speakers?.length) setSpeakers(stored.speakers);
      setSearchParams({ runId: stored.runId }, { replace: true });
    }
  }, [setSearchParams]);
  const [result, setResult] = useState<RunResult | null>(null);
  const [resultError, setResultError] = useState<string | null>(null);

  const showResult =
    done &&
    runId &&
    (status === "decision" || status === "rejection" || status === "escalation");

  useEffect(() => {
    if (!showResult || !runId) {
      setResult(null);
      setResultError(null);
      return;
    }
    let cancelled = false;
    setResultError(null);
    getRunResult(runId)
      .then((data) => {
        if (!cancelled) setResult(data);
      })
      .catch((err) => {
        if (!cancelled) setResultError(err instanceof Error ? err.message : String(err));
      });
    return () => {
      cancelled = true;
    };
  }, [showResult, runId]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const t = topic.trim();
    if (!t) return;
    setError(null);
    setStarting(true);
    try {
      const res = await startCouncil(t, {
        configPath: configPath.trim() || undefined,
        ...(claudeModel ? { model: claudeModel } : {}),
      });
      const nextSpeakers = res.speakers?.length ? res.speakers : [...DEFAULT_SPEAKERS];
      setRunId(res.runId);
      setTopicDisplay(t);
      setSpeakers(nextSpeakers);
      saveActiveRun({
        runId: res.runId,
        topicDisplay: t,
        speakers: nextSpeakers,
      });
      setSearchParams({ runId: res.runId }, { replace: true });
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setStarting(false);
    }
  };

  const canStart = topic.trim().length > 0 && !starting;

  return (
    <div style={LAYOUT}>
      <header style={HEADER}>
        <div style={NAV_STYLE}>
          <Link
            to={runId ? `/?runId=${encodeURIComponent(runId)}` : "/"}
            style={NAV_LINK}
          >
            Console
          </Link>
        </div>
        <form onSubmit={handleSubmit}>
          <div style={FORM_ROW}>
            <label htmlFor="topic" style={{ alignSelf: "flex-start", marginTop: "8px" }}>Topic</label>
            <textarea
              id="topic"
              value={topic}
              onChange={(e) => setTopic(e.target.value)}
              placeholder="e.g. Implementare Invoicing.Api"
              style={TEXTAREA_STYLE}
              disabled={!!runId && !done}
              rows={3}
            />
          </div>
          <div style={{ ...FORM_ROW, marginBottom: 0 }}>
            <label htmlFor="config">Config path (optional)</label>
            <input
              id="config"
              type="text"
              value={configPath}
              onChange={(e) => setConfigPath(e.target.value)}
              placeholder="./council.config.json"
              style={{ ...INPUT_STYLE, minWidth: 200 }}
              disabled={!!runId && !done}
            />
            <label htmlFor="claude-model">Modello Claude</label>
            <select
              id="claude-model"
              value={claudeModel}
              onChange={(e) => setClaudeModel(e.target.value as "" | ClaudeModelId)}
              style={SELECT_STYLE}
              disabled={!!runId && !done}
              aria-label="Modello Claude"
            >
              <option value="">Predefinito (da council.config.json)</option>
              <option value="opus">Opus</option>
              <option value="sonnet">Sonnet</option>
              <option value="haiku">Haiku</option>
            </select>
            <button
              type="submit"
              style={canStart ? BUTTON : BUTTON_DISABLED}
              disabled={!canStart}
            >
              {starting ? "Starting…" : "Launch council"}
            </button>
          </div>
        </form>
        {topicDisplay && (
          <div style={{ fontSize: 13, color: "#8b949e", marginTop: 8 }}>
            Topic: {topicDisplay.slice(0, 100)}
            {topicDisplay.length > 100 ? "…" : ""}
          </div>
        )}
        {runId && (
          <div style={{ fontSize: 13, marginTop: 6 }}>
            Status:{" "}
            <span style={STATUS_BADGE[status ?? "running"] ?? {}}>
              {status ?? "running"}
            </span>
            {" · "}
            <Link
              to={`/team-mates-chat?runId=${encodeURIComponent(runId)}`}
              style={{ color: "#58a6ff", marginRight: 8 }}
            >
              Team Mates Chat (live)
            </Link>
            {done && (
              <button
                type="button"
                style={{ ...BUTTON, marginLeft: 12, background: "#238636" }}
                onClick={() => {
                  clearActiveRun();
                  setRunId(null);
                  setTopic("");
                  setTopicDisplay("");
                  setClaudeModel("");
                  setSpeakers([...DEFAULT_SPEAKERS]);
                  setResult(null);
                  setResultError(null);
                  navigate("/", { replace: true });
                }}
              >
                New run
              </button>
            )}
          </div>
        )}
        {error && (
          <div style={{ color: "#f85149", marginTop: 8, fontSize: 13 }}>
            {error}
          </div>
        )}
      </header>

      {runId ? (
        <div style={{ flex: 1, display: "flex", flexDirection: "column", minHeight: 0 }}>
          <div style={GRID_STYLE}>
            {speakers.map((speaker, index) => (
              <ConsolePanel
                key={speaker}
                title={speaker}
                lines={linesBySpeaker[speaker] ?? []}
                accentColor={getAccentColor(index)}
              />
            ))}
          </div>
          {showResult && (
            <div
              style={{
                flexShrink: 0,
                borderTop: "1px solid #333",
                padding: 12,
                background: "#0d1117",
                maxHeight: "40vh",
                display: "flex",
                flexDirection: "column",
                minHeight: 0,
              }}
            >
              <h3 style={{ margin: "0 0 8px 0", fontSize: 16 }}>
                Risultato
                {result && (
                  <span style={{ fontWeight: 400, color: "#8b949e", marginLeft: 8 }}>
                    — {result.mainFile.name.replace(".md", "")}
                  </span>
                )}
              </h3>
              {resultError && (
                <div style={{ color: "#f85149", fontSize: 13 }}>{resultError}</div>
              )}
              {result && (
                <>
                  <pre
                    style={{
                      flex: 1,
                      margin: 0,
                      padding: 12,
                      overflow: "auto",
                      whiteSpace: "pre-wrap",
                      wordBreak: "break-word",
                      fontSize: 13,
                      background: "#161b22",
                      borderRadius: 6,
                      border: "1px solid #30363d",
                    }}
                  >
                    {result.mainFile.content}
                  </pre>
                  {result.rounds.length > 0 && (
                    <details style={{ marginTop: 8 }}>
                      <summary style={{ cursor: "pointer", fontSize: 13 }}>
                        Round logs ({result.rounds.length})
                      </summary>
                      <div style={{ marginTop: 8 }}>
                        {result.rounds.map((r) => (
                          <details key={r.name} style={{ marginBottom: 8 }}>
                            <summary style={{ cursor: "pointer", fontSize: 12 }}>
                              {r.name}
                            </summary>
                            <pre
                              style={{
                                margin: "4px 0 0 0",
                                padding: 8,
                                whiteSpace: "pre-wrap",
                                wordBreak: "break-word",
                                fontSize: 12,
                                background: "#161b22",
                                borderRadius: 4,
                                maxHeight: 200,
                                overflow: "auto",
                              }}
                            >
                              {r.content}
                            </pre>
                          </details>
                        ))}
                      </div>
                    </details>
                  )}
                </>
              )}
            </div>
          )}
        </div>
      ) : (
        <div
          style={{
            flex: 1,
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            color: "#555",
            fontSize: 14,
          }}
        >
          Enter a topic and click &quot;Launch council&quot; to start
        </div>
      )}
    </div>
  );
}
