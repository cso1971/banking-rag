import { useParams, useNavigate } from "react-router-dom";
import { useMemo, useState } from "react";
import Icon from "@/features/icons/Icon";
import { AgentBadge, AgentGlyph, SpeakersStack } from "@/features/icons/AgentGlyph";
import OutcomePill from "@/features/icons/OutcomePill";
import { useLiveRun } from "@/lib/hooks/useLiveRun";
import { useAgent, useAgentMap } from "@/lib/hooks/useCatalog";
import { formatRelative } from "@/lib/utils/format";
import type { LiveEvent, Run } from "@/lib/api";
import { api } from "@/lib/api";

type View = "split" | "chat" | "timeline";

type NormalEvent =
  | { kind: "status"; t: string; agentId: string; text: string }
  | { kind: "thought"; t: string; agentId: string; text: string }
  | { kind: "message"; t: string; agentId: string; text: string }
  | { kind: "tool"; t: string; agentId: string; toolKind: string; target: string };

function narrativeEvents(events: LiveEvent[]): NormalEvent[] {
  return events.filter(e =>
    e.kind === "status" || e.kind === "thought" || e.kind === "message" || e.kind === "tool"
  ) as NormalEvent[];
}

// Backend emits LiveEvent.agentId as a slug (lowercase, non-alphanumeric → '-'),
// but Run.agents and Run.activeSpeaker carry the original display names
// ("Coordinator", "Product Analyst", …). Slugify on the client for correct
// per-agent bucketing in split/timeline views.
function slugOf(s: string): string {
  return s.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
}

// ISO-8601 timestamp → local HH:MM:SS
function fmtTime(t: string): string {
  const d = new Date(t);
  if (Number.isNaN(d.getTime())) return t;
  return d.toLocaleTimeString(undefined, { hour12: false, hour: "2-digit", minute: "2-digit", second: "2-digit" });
}

export default function RunLive() {
  const { id = "" } = useParams();
  const nav = useNavigate();
  const { run, events } = useLiveRun(id);
  const [view, setView] = useState<View>("split");

  if (!run) return <div className="page"><div className="muted">Loading run…</div></div>;

  const onStop = async () => {
    if (run.outcome !== "running") return;
    if (!confirm(`Stop run "${run.topic.slice(0, 60)}${run.topic.length > 60 ? "…" : ""}"?`)) return;
    try {
      await api.cancelRun(run.id);
    } catch (err) {
      alert(`Failed to stop run: ${err instanceof Error ? err.message : String(err)}`);
    }
  };

  return (
    <div className="page page-run" style={{ display: "flex", flexDirection: "column", gap: 16, height: "100%" }}>
      <RunHead run={run} view={view} setView={setView} onBack={() => nav("/runs")} onStop={onStop}/>
      <RunTopicHead run={run}/>
      <RoundsStrip run={run}/>
      {view === "split"    && <SplitView run={run} events={events}/>}
      {view === "chat"     && <ChatView  run={run} events={events}/>}
      {view === "timeline" && <TimelineView run={run} events={events}/>}
    </div>
  );
}

function RunHead({ run, view, setView, onBack, onStop }: { run: Run; view: View; setView: (v: View) => void; onBack: () => void; onStop: () => void }) {
  const nav = useNavigate();
  const canStop = run.outcome === "running";
  return (
    <div className="run-head">
      <div className="run-head-left">
        <button className="crumb" onClick={() => nav("/dashboard")}>Dashboard</button>
        <Icon name="chevron" size={12} className="muted"/>
        <button className="crumb" onClick={onBack}>Active Runs</button>
        <Icon name="chevron" size={12} className="muted"/>
        <span className="crumb-active mono">{run.id}</span>
      </div>
      <div className="run-head-right">
        <div className="seg">
          <button className={view === "split" ? "on" : ""} onClick={() => setView("split")}><Icon name="grid" size={12}/> split</button>
          <button className={view === "chat" ? "on" : ""} onClick={() => setView("chat")}><Icon name="message" size={12}/> chat</button>
          <button className={view === "timeline" ? "on" : ""} onClick={() => setView("timeline")}><Icon name="activity" size={12}/> timeline</button>
        </div>
        <button className="btn-ghost" disabled><Icon name="pause" size={12}/> Pause</button>
        <button className="btn-danger" onClick={onStop} disabled={!canStop}><Icon name="stop" size={12}/> Stop</button>
      </div>
    </div>
  );
}

function RunTopicHead({ run }: { run: Run }) {
  return (
    <div className="run-topic">
      <div>
        <div className="run-topic-text">{run.topic}</div>
        <div className="run-topic-meta mono" style={{ marginTop: 8 }}>
          <OutcomePill outcome={run.outcome}/>
          <span className="dot-sep"/>
          <span>{run.modelName}</span>
          <span className="dot-sep"/>
          <span>{run.claudeModel}</span>
          <span className="dot-sep"/>
          <span>started {formatRelative(run.startedAt)}</span>
        </div>
      </div>
      <SpeakersStack agents={run.agents} size={22}/>
    </div>
  );
}

function RoundsStrip({ run }: { run: Run }) {
  return (
    <div className="rounds-strip">
      {run.roundsDetail.map(r => (
        <div key={r.n} className={"round-chip round-" + r.state}>
          <span className="round-n mono">R{r.n}</span>
          <span className="round-state">{r.label.split("·")[1]?.trim() || r.state}</span>
        </div>
      ))}
    </div>
  );
}

/* -------- SPLIT VIEW -------- */

function SplitView({ run, events }: { run: Run; events: LiveEvent[] }) {
  const byAgent = useMemo(() => {
    const map: Record<string, NormalEvent[]> = {};
    for (const a of run.agents) map[slugOf(a)] = [];
    for (const e of narrativeEvents(events)) {
      if (map[e.agentId]) map[e.agentId].push(e);
    }
    return map;
  }, [run.agents, events]);

  const activeSlug = run.activeSpeaker ? slugOf(run.activeSpeaker) : null;

  return (
    <div className="split-grid">
      {run.agents.map(displayName => {
        const slug = slugOf(displayName);
        return <AgentPanel key={slug} agentId={slug} events={byAgent[slug] ?? []} active={activeSlug === slug}/>;
      })}
    </div>
  );
}

function AgentPanel({ agentId, events, active }: { agentId: string; events: NormalEvent[]; active: boolean }) {
  const a = useAgent(agentId);
  if (!a) return null;
  return (
    <div className="split-panel" style={{ borderTopColor: a.color }}>
      <div className="split-panel-head">
        <span className="agent-glyph-wrap" style={{ width: 26, height: 26, borderColor: a.color + "66", background: a.color + "15" }}>
          <AgentGlyph agent={a} size={18}/>
        </span>
        <span className="split-panel-name">{a.name}</span>
        <span className="muted mono" style={{ fontSize: "var(--fs-xs)" }}>{a.short}</span>
        <span className="spacer"/>
        {active && <span className="typing"><span className="typing-dots"><span/><span/><span/></span> thinking</span>}
      </div>
      <div className="split-panel-body">
        {events.map((e, i) => <EventRow key={i} event={e}/>)}
        {events.length === 0 && <div className="empty-panel">waiting…</div>}
      </div>
    </div>
  );
}

function EventRow({ event }: { event: NormalEvent }) {
  const ts = fmtTime(event.t);
  if (event.kind === "message") return (
    <div className="event-row event-message"><span className="mono">{ts}</span><span className="event-text">{event.text}</span></div>
  );
  if (event.kind === "thought") return (
    <div className="event-row event-thought">
      <span className="mono">{ts}</span>
      <span className="event-kind">thought</span>
      <span className="event-text thought">{event.text}</span>
    </div>
  );
  if (event.kind === "tool") return (
    <div className="event-row event-tool">
      <span className="mono">{ts}</span>
      <span className="event-tool-kind"><Icon name="wrench" size={11}/> {event.toolKind}</span>
      <span className="event-tool-target mono">{event.target}</span>
    </div>
  );
  return (
    <div className="event-row event-status"><span className="mono">{ts}</span><span className="event-text">{event.text}</span></div>
  );
}

/* -------- CHAT VIEW -------- */

function ChatView({ run, events }: { run: Run; events: LiveEvent[] }) {
  const agents = useAgentMap();
  const messages = useMemo(
    () => [...narrativeEvents(events)].sort((a, b) => a.t.localeCompare(b.t)),
    [events]
  );
  const tools = useMemo(() => messages.filter(m => m.kind === "tool") as Extract<NormalEvent, { kind: "tool" }>[], [messages]);

  const activeSlug = run.activeSpeaker ? slugOf(run.activeSpeaker) : null;

  return (
    <div className="chat-layout">
      <div className="chat-col">
        {messages.map((m, i) => <ChatMessage key={i} m={m}/>)}
        {activeSlug && <TypingBubble agentId={activeSlug}/>}
      </div>
      <div className="chat-sidecar">
        <div className="sidecar-block">
          <div className="sidecar-label">Phase</div>
          <div className="sidecar-phase"><span className="phase-pulse"/> {run.roundsDetail.find(r => r.state === "active")?.label ?? "—"}</div>
          <div className="sidecar-sub muted">Council started {formatRelative(run.startedAt)}</div>
        </div>
        <div className="sidecar-block">
          <div className="sidecar-label">Speakers</div>
          <div className="speakers-list">
            {run.agents.map(displayName => {
              const id = slugOf(displayName);
              const a = agents?.[id];
              const active = activeSlug === id;
              return (
                <div key={id} className="speaker-row">
                  <AgentBadge id={id} size={16}/>
                  <span className="speaker-name">{a?.name ?? displayName}</span>
                  {active && <span className="mono" style={{ color: "var(--warning)", fontSize: 10 }}>● live</span>}
                </div>
              );
            })}
          </div>
        </div>
        <div className="sidecar-block">
          <div className="sidecar-label">Tools touched</div>
          <div className="tools-list">
            {tools.map((t, i) => (
              <div key={i} className="tool-mini">
                <span className="tool-kind">{t.toolKind}</span>
                <span className="tool-target mono">{t.target}</span>
              </div>
            ))}
          </div>
        </div>
        <div className="sidecar-block">
          <div className="sidecar-label">Outcome emerging</div>
          <div className="outcome-card outcome-decision">
            <Icon name="sparkle" size={14}/>
            Decision likely — 2/3 speakers aligned
          </div>
        </div>
      </div>
    </div>
  );
}

function ChatMessage({ m }: { m: NormalEvent }) {
  const a = useAgent(m.agentId);
  if (!a) return null;
  return (
    <div className="chat-msg">
      <div className="chat-msg-gutter">
        <span className="agent-glyph-wrap" style={{ width: 34, height: 34, borderColor: a.color + "55", background: a.color + "10" }}>
          <AgentGlyph agent={a} size={22}/>
        </span>
      </div>
      <div className="chat-msg-body" style={{ borderLeftColor: a.color }}>
        <div className="chat-msg-head">
          <span className="chat-msg-name">{a.name}</span>
          <span className="mono muted" style={{ fontSize: "var(--fs-xs)" }}>{fmtTime(m.t)}</span>
          {m.kind === "thought" && <span className="tag-thought">inner thought</span>}
          {m.kind === "tool"    && <span className="tag-tool">{m.toolKind}</span>}
          {m.kind === "status"  && <span className="tag-thought">status</span>}
        </div>
        {m.kind === "tool" ? (
          <div className="chat-msg-text">
            <span className="muted">ran </span><span className="tool-inline-target mono">{m.target}</span>
            <div className="chat-msg-tool-desc">Result cached in run context.</div>
          </div>
        ) : (
          <div className={"chat-msg-text" + (m.kind === "thought" ? " thought" : "")}>{m.text}</div>
        )}
      </div>
    </div>
  );
}

function TypingBubble({ agentId }: { agentId: string }) {
  const a = useAgent(agentId);
  if (!a) return null;
  return (
    <div className="chat-msg">
      <div className="chat-msg-gutter">
        <span className="agent-glyph-wrap" style={{ width: 34, height: 34, borderColor: a.color + "55", background: a.color + "10" }}>
          <AgentGlyph agent={a} size={22}/>
        </span>
      </div>
      <div className="typing-large">
        <span className="chat-msg-name">{a.name}</span>
        <span className="muted" style={{ margin: "0 8px" }}>is drafting</span>
        <span className="typing-dots"><span/><span/><span/></span>
      </div>
    </div>
  );
}

/* -------- TIMELINE VIEW -------- */

function TimelineView({ run, events }: { run: Run; events: LiveEvent[] }) {
  const agents = useAgentMap();
  const normals = useMemo(() => narrativeEvents(events), [events]);
  const tools   = normals.filter(e => e.kind === "tool") as Extract<NormalEvent, { kind: "tool" }>[];
  const COLS = 40;
  const toCol = (t: string) => {
    const [mm, ss] = t.split(":").map(Number);
    const total = (mm ?? 0) * 60 + (ss ?? 0);
    return Math.min(COLS - 1, Math.floor((total / 140) * COLS));
  };
  const byAgent: Record<string, NormalEvent[]> = {};
  for (const a of run.agents) byAgent[slugOf(a)] = [];
  for (const e of normals) if (byAgent[e.agentId]) byAgent[e.agentId].push(e);

  return (
    <div className="timeline-layout">
      <div className="timeline-scale">
        <div className="timeline-scale-label">00:00</div>
        <div className="timeline-scale-label align-right">02:20</div>
      </div>
      {run.agents.map(displayName => {
        const id = slugOf(displayName);
        const a = agents?.[id];
        const lane = byAgent[id] ?? [];
        return (
          <div className="swim-lane" key={id}>
            <div className="swim-head">
              <AgentBadge id={id} size={18}/>
              <span>{a?.name ?? id}</span>
              <span className="mono muted" style={{ fontSize: 10 }}>{a?.short ?? ""}</span>
            </div>
            <div className="swim-track">
              {lane.map((e, i) => {
                const col = toCol(e.t);
                const left = `${(col / COLS) * 100}%`;
                return (
                  <div key={i} className={"swim-dot swim-" + e.kind} style={{ left, borderColor: a?.color, color: e.kind === "message" ? a?.color : undefined, background: e.kind === "message" ? a?.color : undefined }} title={`${e.t} · ${e.kind}`}>
                    <Icon name={e.kind === "message" ? "message" : e.kind === "tool" ? "wrench" : e.kind === "thought" ? "quill" : "dot"} size={10}/>
                  </div>
                );
              })}
            </div>
          </div>
        );
      })}
      <div className="timeline-detail">
        <div className="timeline-detail-head">Last events</div>
        <div className="timeline-detail-list">
          {[...tools].reverse().map((t, i) => (
            <div key={i} className="event-row">
              <span className="mono">{fmtTime(t.t)}</span>
              <AgentBadge id={t.agentId} size={14}/>
              <span className="event-tool-kind"><Icon name="wrench" size={11}/> {t.toolKind}</span>
              <span className="event-tool-target mono">{t.target}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
