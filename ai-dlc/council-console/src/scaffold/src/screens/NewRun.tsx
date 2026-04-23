import { useState } from "react";
import { useNavigate } from "react-router-dom";
import Icon from "@/features/icons/Icon";
import { SpeakersStack } from "@/features/icons/AgentGlyph";
import { useModels } from "@/lib/hooks/useCatalog";
import { api } from "@/lib/api";
import type { ClaudeModel } from "@/lib/api";

export default function NewRun() {
  const nav = useNavigate();
  const models = useModels() ?? [];
  const [topic, setTopic] = useState("");
  const [selectedModel, setSelectedModel] = useState("hub-spoke");
  const [claude, setClaude] = useState<ClaudeModel>("sonnet-4.5");
  const [maxRounds, setMaxRounds] = useState(3);
  const [starting, setStarting] = useState(false);

  const suggestions = [
    "Move image processing to a dedicated service behind a queue",
    "Kill long-lived feature branches, adopt trunk-based",
    "Replace custom feature flags with LaunchDarkly",
    "Introduce canary policy for schema migrations"
  ];
  const recent = ["checkout p95 SLO", "webhook retry semantics", "OIDC rollout", "observability consolidation"];
  const current = models.find(m => m.id === selectedModel);

  async function start() {
    if (!topic.trim() || !current) return;
    setStarting(true);
    try {
      const run = await api.startRun({ topic, modelId: selectedModel, claudeModel: claude, maxRounds });
      nav(`/runs/${run.id}`);
    } finally {
      setStarting(false);
    }
  }

  return (
    <div className="page page-narrow composer">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">New Run</div>
          <h1 className="page-title">What should the council decide?</h1>
          <p className="page-lede">Write the topic like a one-line memo. The council will ask clarifying questions only if it has to.</p>
        </div>
      </div>

      <div>
        <div className="field-label">Topic</div>
        <textarea className="composer-topic" rows={3} value={topic} onChange={e => setTopic(e.target.value)}
          placeholder="e.g. Migrate event bus from Redis Streams to NATS JetStream for the checkout pipeline"/>
      </div>

      <div className="composer-chips-row">
        <div>
          <div className="chips-label">Recommended topics</div>
          <div className="chips">
            {suggestions.map(s => (
              <button key={s} className="chip chip-rec" onClick={() => setTopic(s)}>
                <Icon name="sparkle" size={10}/> {s}
              </button>
            ))}
          </div>
        </div>
        <div>
          <div className="chips-label">Recent</div>
          <div className="chips">
            {recent.map(s => <button key={s} className="chip chip-recent" onClick={() => setTopic(s)}>{s}</button>)}
          </div>
        </div>
      </div>

      <div>
        <div className="field-label">Council model</div>
        <div className="model-picker">
          {models.slice(0, 4).map(m => (
            <button key={m.id}
              className={"model-tile" + (selectedModel === m.id ? " selected" : "")}
              onClick={() => setSelectedModel(m.id)}>
              <div className="model-tile-top">
                <span className="model-pattern mono">{m.pattern}</span>
                {selectedModel === m.id && <Icon name="check" size={14} style={{ color: "var(--accent)" }}/>}
              </div>
              <div className="model-tile-name">{m.name}</div>
              <div className="model-tile-desc">{m.desc}</div>
              <div className="model-tile-foot">
                <SpeakersStack agents={m.agents} size={18}/>
              </div>
            </button>
          ))}
        </div>
        <button className="link-btn" style={{ marginTop: 8 }} onClick={() => nav("/models")}>
          Browse all {models.length} models <Icon name="chevron" size={12}/>
        </button>
      </div>

      <div className="composer-grid">
        <div>
          <div className="field-label">Claude model</div>
          <div className="seg" style={{ marginTop: 6 }}>
            {(["sonnet-4.5", "opus-4.1", "haiku-4.5"] as ClaudeModel[]).map(c => (
              <button key={c} className={claude === c ? "on" : ""} onClick={() => setClaude(c)}>{c}</button>
            ))}
          </div>
        </div>
        <div>
          <div className="field-label">Max rounds</div>
          <div style={{ display: "flex", gap: 10, alignItems: "center", marginTop: 6 }}>
            <input type="range" min={1} max={8} value={maxRounds} onChange={e => setMaxRounds(+e.target.value)} style={{ flex: 1, accentColor: "var(--accent)" }}/>
            <span className="mono" style={{ minWidth: 20, textAlign: "center" }}>{maxRounds}</span>
            <span className="muted" style={{ fontSize: "var(--fs-xs)" }}>rounds before escalation</span>
          </div>
        </div>
      </div>

      {current && (
        <div>
          <div className="field-label">Config path</div>
          <input className="input-mono" value={current.configPath} readOnly/>
        </div>
      )}

      <div className="composer-foot">
        {current && (
          <div className="composer-summary">
            Starting a <b>{current.name}</b> council with
            <SpeakersStack agents={current.agents} size={16}/>
            on <span className="mono">{claude}</span>.
          </div>
        )}
        <div style={{ display: "flex", gap: 8 }}>
          <button className="btn-ghost" onClick={() => nav("/dashboard")}>Cancel</button>
          <button className="btn-primary btn-lg" disabled={!topic.trim() || starting} onClick={start}>
            {starting ? "Starting…" : "Start run"} <Icon name="arrow" size={14}/>
          </button>
        </div>
      </div>
    </div>
  );
}
