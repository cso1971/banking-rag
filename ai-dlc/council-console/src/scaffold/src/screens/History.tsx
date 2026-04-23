import { useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import Icon from "@/features/icons/Icon";
import { SpeakersStack } from "@/features/icons/AgentGlyph";
import OutcomePill from "@/features/icons/OutcomePill";
import { useRuns } from "@/lib/hooks/useRuns";
import { useModels } from "@/lib/hooks/useCatalog";
import { formatDuration, formatRelative } from "@/lib/utils/format";
import type { Outcome } from "@/lib/api";

export default function History() {
  const nav = useNavigate();
  const [q, setQ] = useState("");
  const [outcome, setOutcome] = useState<Outcome | "all">("all");
  const [modelId, setModelId] = useState("all");
  const { data: all } = useRuns();
  const models = useModels() ?? [];

  const runs = useMemo(() => {
    return (all ?? []).filter(r => {
      if (r.outcome === "running") return false;
      if (outcome !== "all" && r.outcome !== outcome) return false;
      if (modelId !== "all" && r.modelId !== modelId) return false;
      if (q && !r.topic.toLowerCase().includes(q.toLowerCase()) && !r.id.includes(q)) return false;
      return true;
    });
  }, [all, outcome, modelId, q]);

  const counts = useMemo(() => {
    const src = all ?? [];
    return {
      all: src.filter(r => r.outcome !== "running").length,
      decision: src.filter(r => r.outcome === "decision").length,
      rejection: src.filter(r => r.outcome === "rejection").length,
      escalation: src.filter(r => r.outcome === "escalation").length
    };
  }, [all]);

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Archive</div>
          <h1 className="page-title">Run History</h1>
          <p className="page-lede">{counts.all} completed runs. Filter, search, pin, or compare any two.</p>
        </div>
        <div className="page-actions">
          <button className="btn-ghost"><Icon name="download" size={13}/> Export</button>
        </div>
      </div>

      <div className="toolbar">
        <div className="search-field">
          <Icon name="search" size={13}/>
          <input placeholder="Search topics, run ids, authors…" value={q} onChange={e => setQ(e.target.value)}/>
        </div>
        <div className="seg seg-big">
          <button className={outcome === "all" ? "on" : ""} onClick={() => setOutcome("all")}>All <span className="count-badge">{counts.all}</span></button>
          <button className={outcome === "decision" ? "on" : ""} onClick={() => setOutcome("decision")}>Decision <span className="count-badge">{counts.decision}</span></button>
          <button className={outcome === "rejection" ? "on" : ""} onClick={() => setOutcome("rejection")}>Rejection <span className="count-badge">{counts.rejection}</span></button>
          <button className={outcome === "escalation" ? "on" : ""} onClick={() => setOutcome("escalation")}>Escalation <span className="count-badge">{counts.escalation}</span></button>
        </div>
        <select className="input input-small" style={{ maxWidth: 180 }} value={modelId} onChange={e => setModelId(e.target.value)}>
          <option value="all">All models</option>
          {models.map(m => <option key={m.id} value={m.id}>{m.name}</option>)}
        </select>
      </div>

      <div className="table">
        <div className="table-head">
          <div>Outcome</div><div>Topic</div><div>Speakers</div><div>Model</div>
          <div className="align-right">Rounds</div><div className="align-right">Duration</div>
          <div className="align-right">Started</div><div/>
        </div>
        {runs.map(r => (
          <button key={r.id} className="table-row" onClick={() => nav(`/runs/${r.id}`)}>
            <div><OutcomePill outcome={r.outcome}/></div>
            <div className="run-row-topic">
              <div className="tbl-topic-text">{r.topic}</div>
              <div className="tbl-topic-sub mono muted">{r.id} · by {r.author}</div>
            </div>
            <div className="tbl-speakers"><SpeakersStack agents={r.agents} size={16}/></div>
            <div className="mono" style={{ fontSize: "var(--fs-sm)" }}>{r.modelName}</div>
            <div className="mono align-right">{r.rounds}</div>
            <div className="mono align-right">{formatDuration(r.durationMs)}</div>
            <div className="mono align-right muted" style={{ fontSize: "var(--fs-xs)" }}>{formatRelative(r.startedAt)}</div>
            <Icon name="chevron" size={12} className="muted"/>
          </button>
        ))}
      </div>
    </div>
  );
}
