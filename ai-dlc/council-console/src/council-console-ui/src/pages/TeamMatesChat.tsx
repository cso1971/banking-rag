import React, { useState, useEffect, useLayoutEffect, useRef, useMemo } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { loadActiveRun } from "../activeRunSession";
import ReactMarkdown from "react-markdown";
import { useRunStream } from "../useRunStream";
import { mergeLinesBySpeakerToLogMessages } from "../mergeRunLinesToChatMessages";

// Pattern per rilevare contenuto markdown (titoli, liste, codice, grassetto, ecc.)
const HAS_MARKDOWN = /(^#{1,6}\s|\*\*[^*]+\*\*|\n[-*]\s|\n\d+\.\s|```[\s\S]*?```|\[.+\]\(.+\))/m;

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

const CHAT_CONTAINER: React.CSSProperties = {
  flex: 1,
  overflow: "auto",
  padding: "16px",
  display: "flex",
  flexDirection: "column",
  gap: "12px",
};

const MESSAGE_STYLE: React.CSSProperties = {
  display: "flex",
  gap: "12px",
  maxWidth: "80%",
  animation: "fadeIn 0.3s ease-in",
};

const MESSAGE_STYLE_LEFT: React.CSSProperties = {
  ...MESSAGE_STYLE,
  alignSelf: "flex-start",
  flexDirection: "row",
};

const MESSAGE_STYLE_RIGHT: React.CSSProperties = {
  ...MESSAGE_STYLE,
  alignSelf: "flex-end",
  flexDirection: "row-reverse",
};

const AVATAR_STYLE: React.CSSProperties = {
  width: "40px",
  height: "40px",
  borderRadius: "50%",
  flexShrink: 0,
  objectFit: "cover",
  border: "2px solid #333",
};

const MESSAGE_CONTENT_BASE: React.CSSProperties = {
  padding: "12px 16px",
  borderRadius: "12px",
  flex: 1,
  wordBreak: "break-word",
};

// Sfondo e bordo per interlocutore (toni scuri per tema dark)
const AGENT_STYLES: Record<string, { bg: string; border: string; accent: string }> = {
  "Coordinator":     { bg: "rgba(88, 166, 255, 0.14)",  border: "1px solid rgba(88, 166, 255, 0.35)",  accent: "#58a6ff" },
  "Product Analyst": { bg: "rgba(63, 185, 80, 0.14)",  border: "1px solid rgba(63, 185, 80, 0.35)",  accent: "#3fb950" },
  "Architect":       { bg: "rgba(163, 113, 247, 0.14)", border: "1px solid rgba(163, 113, 247, 0.35)", accent: "#a371f7" },
  "QA Strategist":   { bg: "rgba(212, 167, 44, 0.14)",  border: "1px solid rgba(212, 167, 44, 0.35)",  accent: "#d4a72c" },
};
const DEFAULT_AGENT_STYLE = { bg: "rgba(139, 148, 158, 0.12)", border: "1px solid #30363d", accent: "#8b949e" };

function getAgentStyle(agent: string) {
  return AGENT_STYLES[agent] ?? DEFAULT_AGENT_STYLE;
}

const MESSAGE_HEADER: React.CSSProperties = {
  display: "flex",
  alignItems: "center",
  gap: "8px",
  marginBottom: "6px",
};

const AGENT_NAME: React.CSSProperties = {
  fontWeight: 600,
  fontSize: "14px",
  color: "#58a6ff",
};

const TIMESTAMP: React.CSSProperties = {
  fontSize: "11px",
  color: "#8b949e",
};

const MESSAGE_TEXT: React.CSSProperties = {
  fontSize: "14px",
  lineHeight: "1.6",
  whiteSpace: "pre-wrap",
  color: "#e6edf3",
};

const INPUT_STYLE: React.CSSProperties = {
  padding: "8px 12px",
  borderRadius: 6,
  border: "1px solid #333",
  background: "#0d1117",
  color: "#eee",
  fontSize: 14,
  width: "100%",
  maxWidth: "600px",
};

const LOADING: React.CSSProperties = {
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  height: "100%",
  color: "#8b949e",
};

const ERROR: React.CSSProperties = {
  color: "#f85149",
  padding: "16px",
  background: "#1a1a2e",
  borderRadius: "6px",
  margin: "16px",
};

// Avatar mapping - use relative paths that work with Vite proxy
const AVATAR_MAP: Record<string, string> = {
  "Coordinator": "/agents-avatars/agents.png",
  "Product Analyst": "/agents-avatars/Product.png",
  "Architect": "/agents-avatars/Architect.png",
  "QA Strategist": "/agents-avatars/Tester.png",
};

function getAvatarForAgent(agent: string): string {
  return AVATAR_MAP[agent] || "/agents-avatars/agents.png";
}

function formatContent(content: string): React.ReactNode {
  // Clean up markdown formatting for better readability
  let cleaned = content
    .replace(/\*\*(.*?)\*\*/g, "$1") // Remove bold
    .replace(/\*(.*?)\*/g, "$1") // Remove italic
    .replace(/`(.*?)`/g, "$1") // Remove inline code
    .trim();

  // Rileva e spiega tool calls tecnici (in ordine di specificità)
  // Usiamo pattern permissivi per catturare anche messaggi troncati o multilinea
  
  // Gestione speciale per Agent({...}) - estrai il nome dell'agente destinatario
  const agentCallMatch = cleaned.match(/Agent\(\{"description":"([^"]+)"/);
  if (agentCallMatch) {
    const targetAgent = agentCallMatch[1];

    return (
      <div>
        <div style={{
          fontSize: "12px",
          color: "#8b949e",
          fontStyle: "italic",
          marginBottom: "8px",
          padding: "8px 12px",
          background: "#161b22",
          borderRadius: "6px",
          border: "1px solid #30363d",
        }}>
          🤝 L'interlocutore sta inviando un messaggio all'agente <strong style={{ color: "#58a6ff" }}>{targetAgent}</strong>.
        </div>
        <details style={{ fontSize: "11px", color: "#6e7681" }}>
          <summary style={{ cursor: "pointer", marginBottom: "4px", color: "#8b949e" }}>
            Dettagli tecnici (clicca per espandere)
          </summary>
          <div style={{
            fontSize: "11px",
            color: "#6e7681",
            fontFamily: "ui-monospace, monospace",
            whiteSpace: "pre-wrap",
            wordBreak: "break-word",
            opacity: 0.8,
            marginTop: "4px",
            padding: "8px",
            background: "#0d1117",
            borderRadius: "4px",
          }}>
            {cleaned}
          </div>
        </details>
      </div>
    );
  }
  
  const toolCallPatterns = [
    {
      pattern: /Bash\(\{"command":"curl[^"]*agent-log/s,
      explanation: "💬 Il Team Mate sta inviando un messaggio al sistema di coordinamento. Questa è un'operazione automatica di comunicazione interna tra i membri del team.",
    },
    {
      pattern: /Bash\(\{"command":"/s,
      explanation: "⚙️ Il Team Mate sta eseguendo un comando per ottenere informazioni o eseguire un'operazione. Questi comandi sono necessari per il funzionamento del sistema.",
    },
    {
      pattern: /Read\(\{"file_path":"/s,
      explanation: "📖 Il Team Mate sta leggendo un file per analizzare il codice o la documentazione. Questo gli permette di capire meglio il contesto del progetto.",
    },
    {
      pattern: /Write\(\{"file_path":"/s,
      explanation: "✍️ Il Team Mate sta scrivendo o aggiornando un file con le sue analisi o decisioni. Questo è il risultato del suo lavoro di analisi.",
    },
    {
      pattern: /Agent\(\{/s,
      explanation: "🤝 Il Team Mate sta comunicando con un altro membro del team per condividere informazioni o richiedere un'opinione.",
    },
    {
      pattern: /\[tool_call\]/,
      explanation: "🔧 Operazione tecnica: il Team Mate sta utilizzando uno strumento per completare il suo lavoro.",
    },
  ];

  // Cerca pattern tecnici e aggiungi spiegazioni
  for (const { pattern, explanation } of toolCallPatterns) {
    if (pattern.test(cleaned)) {
      return (
        <div>
          <div style={{
            fontSize: "12px",
            color: "#8b949e",
            fontStyle: "italic",
            marginBottom: "8px",
            padding: "8px 12px",
            background: "#161b22",
            borderRadius: "6px",
            border: "1px solid #30363d",
          }}>
            {explanation}
          </div>
          <details style={{ fontSize: "11px", color: "#6e7681" }}>
            <summary style={{ cursor: "pointer", marginBottom: "4px", color: "#8b949e" }}>
              Dettagli tecnici (clicca per espandere)
            </summary>
            <div style={{
              fontSize: "11px",
              color: "#6e7681",
              fontFamily: "ui-monospace, monospace",
              whiteSpace: "pre-wrap",
              wordBreak: "break-word",
              opacity: 0.8,
              marginTop: "4px",
              padding: "8px",
              background: "#0d1117",
              borderRadius: "4px",
            }}>
              {cleaned}
            </div>
          </details>
        </div>
      );
    }
  }

  // Se il contenuto contiene markdown, mostra sezione comprimibile con markdown formattato
  if (HAS_MARKDOWN.test(cleaned)) {
    // Estrai il primo titolo (riga che inizia con #) come anteprima
    const titleMatch = cleaned.match(/^#{1,6}\s+(.+)$/m);
    const previewTitle = titleMatch
      ? titleMatch[1].trim().replace(/\*\*/g, "").slice(0, 120)
      : cleaned.split("\n").find((l) => l.trim().length > 0)?.trim().replace(/\*\*/g, "").slice(0, 120) ?? "Messaggio con formattazione";
    const previewLabel = previewTitle.length >= 120 ? `${previewTitle}…` : previewTitle;

    return (
      <div style={{
        borderLeft: "3px solid #58a6ff",
        paddingLeft: "10px",
        marginLeft: "-2px",
        borderRadius: "0 6px 6px 0",
        background: "rgba(88, 166, 255, 0.04)",
      }}>
        <span style={{
          display: "inline-block",
          fontSize: "10px",
          fontWeight: 600,
          color: "#58a6ff",
          textTransform: "uppercase",
          letterSpacing: "0.05em",
          marginBottom: "6px",
        }}>
          Markdown
        </span>
        <details style={{ marginTop: "2px" }}>
          <summary style={{
            cursor: "pointer",
            color: "#8b949e",
            fontSize: "12px",
            marginBottom: "4px",
          }}>
            📄 {previewLabel} (clicca per espandere)
          </summary>
          <div
            className="team-mates-chat-markdown"
            style={{
              marginTop: "8px",
              padding: "12px",
              background: "#161b22",
              borderRadius: "8px",
              border: "1px solid #30363d",
              fontSize: "14px",
              lineHeight: "1.6",
            }}
          >
            <ReactMarkdown
              components={{
                h1: ({ children }) => <h1 style={{ fontSize: "1.25em", margin: "12px 0 6px", color: "#e6edf3" }}>{children}</h1>,
                h2: ({ children }) => <h2 style={{ fontSize: "1.15em", margin: "10px 0 4px", color: "#e6edf3" }}>{children}</h2>,
                h3: ({ children }) => <h3 style={{ fontSize: "1.05em", margin: "8px 0 4px", color: "#e6edf3" }}>{children}</h3>,
                p: ({ children }) => <p style={{ margin: "6px 0", color: "#e6edf3" }}>{children}</p>,
                ul: ({ children }) => <ul style={{ margin: "6px 0", paddingLeft: "20px", color: "#e6edf3" }}>{children}</ul>,
                ol: ({ children }) => <ol style={{ margin: "6px 0", paddingLeft: "20px", color: "#e6edf3" }}>{children}</ol>,
                li: ({ children }) => <li style={{ margin: "2px 0" }}>{children}</li>,
                strong: ({ children }) => <strong style={{ color: "#58a6ff" }}>{children}</strong>,
                code: ({ className, children }) => {
                  const isBlock = className?.startsWith("language-");
                  return isBlock ? (
                    <pre style={{
                      background: "#0d1117",
                      padding: "12px",
                      borderRadius: "6px",
                      overflow: "auto",
                      fontSize: "12px",
                      margin: "8px 0",
                      border: "1px solid #30363d",
                    }}>
                      <code>{children}</code>
                    </pre>
                  ) : (
                    <code style={{
                      background: "#0d1117",
                      padding: "2px 6px",
                      borderRadius: "4px",
                      fontSize: "13px",
                      border: "1px solid #30363d",
                    }}>{children}</code>
                  );
                },
                blockquote: ({ children }) => (
                  <blockquote style={{
                    borderLeft: "4px solid #58a6ff",
                    margin: "6px 0",
                    paddingLeft: "12px",
                    color: "#8b949e",
                  }}>{children}</blockquote>
                ),
              }}
            >
              {cleaned}
            </ReactMarkdown>
          </div>
        </details>
      </div>
    );
  }

  // Contenuto normale senza markdown
  return cleaned;
}

export default function TeamMatesChat() {
  const [searchParams, setSearchParams] = useSearchParams();
  const runIdFromUrl = searchParams.get("runId");

  useLayoutEffect(() => {
    const url = new URLSearchParams(window.location.search).get("runId")?.trim();
    if (url) return;
    const stored = loadActiveRun();
    if (stored?.runId) {
      setSearchParams({ runId: stored.runId }, { replace: true });
    }
  }, [setSearchParams]);

  const [runIdInput, setRunIdInput] = useState(() => searchParams.get("runId")?.trim() ?? "");
  const [connectedRunId, setConnectedRunId] = useState<string | null>(() =>
    searchParams.get("runId")?.trim() ?? null
  );
  const [error, setError] = useState<string | null>(null);
  const chatEndRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const r = runIdFromUrl?.trim();
    if (r) {
      setConnectedRunId(r);
      setRunIdInput(r);
    }
  }, [runIdFromUrl]);

  const { linesBySpeaker, done, status } = useRunStream(connectedRunId);

  const messages = useMemo(
    () => mergeLinesBySpeakerToLogMessages(linesBySpeaker),
    [linesBySpeaker]
  );

  useEffect(() => {
    if (messages.length > 0) {
      chatEndRef.current?.scrollIntoView({ behavior: "smooth" });
    }
  }, [messages.length]);

  const handleConnectLive = (e: React.FormEvent) => {
    e.preventDefault();
    const id = runIdInput.trim();
    if (!id) return;
    setError(null);
    setConnectedRunId(id);
  };

  const STATUS_BADGE: Record<string, React.CSSProperties> = {
    running: { color: "#d4a72c", fontWeight: 600 },
    decision: { color: "#3fb950" },
    rejection: { color: "#f85149" },
    escalation: { color: "#58a6ff" },
    completed: { color: "#8b949e" },
    error: { color: "#f85149" },
  };

  const emptyHint = connectedRunId
    ? done && messages.length === 0
      ? "Run terminato. Nessun messaggio ricevuto in questa sessione."
      : "In attesa di messaggi dallo stream…"
    : "Inserisci il Run ID di una sessione avviata dalla Console e clicca Connetti (stesso stream dei pannelli).";

  const navRunId =
    runIdFromUrl?.trim() || connectedRunId || loadActiveRun()?.runId || "";
  const consoleHref = navRunId ? `/?runId=${encodeURIComponent(navRunId)}` : "/";

  return (
    <div style={LAYOUT}>
      <header style={HEADER}>
        <div style={{ display: "flex", gap: "12px", marginBottom: "12px" }}>
          <Link
            to={consoleHref}
            style={{ padding: "6px 12px", borderRadius: 4, background: "#0d1117", color: "#58a6ff", textDecoration: "none", fontSize: 14, border: "1px solid #30363d" }}
          >
            Console
          </Link>
        </div>
        <h1 style={{ margin: "0 0 12px 0", fontSize: "20px" }}>Team Mates Chat</h1>

        <form onSubmit={handleConnectLive} style={{ display: "flex", gap: "8px", alignItems: "center", flexWrap: "wrap" }}>
          <input
            type="text"
            value={runIdInput}
            onChange={(e) => setRunIdInput(e.target.value)}
            placeholder="Run ID (es. da Console dopo Launch council)"
            style={{ ...INPUT_STYLE, minWidth: "280px" }}
          />
          <button
            type="submit"
            disabled={!runIdInput.trim()}
            style={{
              padding: "8px 20px",
              borderRadius: 6,
              border: "none",
              background: !runIdInput.trim() ? "#333" : "#238636",
              color: "#fff",
              fontWeight: 600,
              cursor: !runIdInput.trim() ? "not-allowed" : "pointer",
              fontSize: 14,
            }}
          >
            Connetti
          </button>
          {connectedRunId && (
            <span style={{ fontSize: 13, color: "#8b949e" }}>
              Run: <code style={{ color: "#58a6ff" }}>{connectedRunId}</code>
              {" · "}
              Stato:{" "}
              <span style={STATUS_BADGE[status ?? "running"] ?? {}}>
                {done ? (status ?? "completato") : status ?? "running"}
              </span>
            </span>
          )}
        </form>
      </header>

      {error && <div style={ERROR}>Error: {error}</div>}

      <div style={CHAT_CONTAINER}>
        {messages.length === 0 ? (
          <div style={LOADING}>{emptyHint}</div>
        ) : (
          (() => {
            // Calcola l'allineamento per ogni messaggio basandosi sul cambio di interlocutore
            let currentAlignment = false; // false = left, true = right
            let lastAgent: string | null = null;
            
            return messages.map((msg, index) => {
              const avatarSrc = getAvatarForAgent(msg.agent);
              
              // Se cambia l'interlocutore, alterna l'allineamento
              if (lastAgent !== null && lastAgent !== msg.agent) {
                currentAlignment = !currentAlignment;
              }
              lastAgent = msg.agent;
              
              const messageStyle = currentAlignment ? MESSAGE_STYLE_RIGHT : MESSAGE_STYLE_LEFT;
              const hasMarkdown = HAS_MARKDOWN.test(msg.content);
              const agentStyle = getAgentStyle(msg.agent);
              const contentStyle: React.CSSProperties = {
                ...MESSAGE_CONTENT_BASE,
                background: agentStyle.bg,
                border: agentStyle.border,
                ...(hasMarkdown && {
                  ...(currentAlignment
                    ? { borderRight: `4px solid ${agentStyle.accent}` }
                    : { borderLeft: `4px solid ${agentStyle.accent}` }),
                }),
              };
              
              return (
                <div key={`${msg.timestamp}-${index}`} style={messageStyle}>
                  <img
                    src={avatarSrc}
                    alt={msg.agent}
                    style={AVATAR_STYLE}
                    loading="lazy"
                    onError={(e) => {
                      const target = e.target as HTMLImageElement;
                      // Prevent infinite loop by checking if already set to fallback
                      if (!target.src.endsWith("agents.png")) {
                        target.src = "/agents-avatars/agents.png";
                        target.onerror = null; // Remove error handler to prevent loop
                      }
                    }}
                  />
                  <div style={contentStyle}>
                    <div style={MESSAGE_HEADER}>
                      <span style={{ ...AGENT_NAME, color: agentStyle.accent }}>{msg.agent}</span>
                      {msg.intermediate === true && (
                        <span style={{ fontSize: "10px", color: "#6e7681", fontWeight: 600 }}>[step]</span>
                      )}
                      <span style={TIMESTAMP}>{msg.timestamp}</span>
                    </div>
                    <div style={MESSAGE_TEXT}>
                      {formatContent(msg.content)}
                    </div>
                  </div>
                </div>
              );
            });
          })()
        )}
        <div ref={chatEndRef} />
      </div>
    </div>
  );
}
