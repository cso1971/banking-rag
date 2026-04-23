import { useNavigate } from "react-router-dom";
import Icon from "@/features/icons/Icon";
import { SpeakersStack } from "@/features/icons/AgentGlyph";
import OutcomePill from "@/features/icons/OutcomePill";
import { useActiveRuns, useRuns } from "@/lib/hooks/useRuns";
import { formatDuration, formatRelative } from "@/lib/utils/format";
import { ActiveRunCard } from "./Dashboard";

export default function Runs() {
  const nav = useNavigate();
  const active = useActiveRuns() ?? [];
  const { data } = useRuns();
  const recent = (data ?? []).filter(r => r.outcome !== "running").slice(0, 4);
  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Active</div>
          <h1 className="page-title">Active Runs</h1>
          <p className="page-lede">Councils deliberating right now. Open any run to watch its stream.</p>
        </div>
      </div>

      <div className="active-grid">
        {active.map(r => <ActiveRunCard key={r.id} run={r} onClick={() => nav(`/runs/${r.id}`)}/>)}
      </div>

      <div className="section">
        <div className="section-head"><div className="section-title">Just finished</div></div>
        <div className="run-list">
          {recent.map(r => (
            <button key={r.id} className="run-row" onClick={() => nav(`/runs/${r.id}`)}>
              <OutcomePill outcome={r.outcome}/>
              <div className="run-row-topic">
                <div className="run-row-title">{r.topic}</div>
                <div className="run-row-sub mono">{r.id} · {r.modelName} · {formatRelative(r.startedAt)}</div>
              </div>
              <div className="run-row-speakers"><SpeakersStack agents={r.agents} size={16}/></div>
              <div className="run-row-duration mono">{formatDuration(r.durationMs)}</div>
              <Icon name="chevron" size={12} className="muted"/>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
