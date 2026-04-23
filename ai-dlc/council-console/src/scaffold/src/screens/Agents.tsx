import { useState } from "react";
import Icon from "@/features/icons/Icon";
import { AgentGlyph } from "@/features/icons/AgentGlyph";
import { useAgents } from "@/lib/hooks/useCatalog";
import type { Agent } from "@/lib/api";

export default function Agents() {
  const list = useAgents() ?? [];
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const selected: Agent | null = list.find(a => a.id === selectedId) ?? list[0] ?? null;

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Roster</div>
          <h1 className="page-title">Agents</h1>
          <p className="page-lede">Each agent is a specialist with its own system prompt, skill profile, and history.</p>
        </div>
        <div className="page-actions"><button className="btn-ghost"><Icon name="plus" size={13}/> New agent</button></div>
      </div>

      <div className="agents-layout">
        <div className="agents-grid">
          {list.map(a => (
            <button key={a.id}
              className={"agent-tile" + (selected?.id === a.id ? " selected" : "")}
              onClick={() => setSelectedId(a.id)}>
              <div className="agent-tile-glyph" style={{ borderColor: a.color + "66", background: a.color + "12" }}>
                <AgentGlyph agent={a} size={30}/>
              </div>
              <div className="agent-tile-name">{a.name}</div>
              <div className="agent-tile-role">{a.role}</div>
              <div className="agent-tile-stats mono">
                <span>{a.stats.runs} runs</span>
                <span>{Math.round(a.stats.decisionRate * 100)}% decision</span>
              </div>
            </button>
          ))}
        </div>

        {selected && (
          <div className="agent-detail">
            <div className="agent-detail-head">
              <div className="agent-detail-glyph" style={{ borderColor: selected.color + "66", background: selected.color + "15" }}>
                <AgentGlyph agent={selected} size={40}/>
              </div>
              <div>
                <div className="agent-detail-name">{selected.name}</div>
                <div className="muted mono" style={{ fontSize: "var(--fs-xs)" }}>{selected.short} · agent/{selected.id}</div>
              </div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Role</div>
              <div style={{ fontSize: "var(--fs-sm)", color: "var(--fg-2)" }}>{selected.role}</div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">System prompt</div>
              <pre className="viewer-pre small">{selected.prompt}</pre>
            </div>

            {selected.instances.length > 1 && (
              <div className="detail-section">
                <div className="detail-label mono">Instances</div>
                <details style={{ marginTop: 4 }}>
                  <summary style={{ cursor: "pointer", opacity: 0.8, fontSize: "var(--fs-sm)" }}>
                    {selected.instances.length} instances across council models
                  </summary>
                  <ul style={{ listStyle: "none", padding: 0, marginTop: 8 }}>
                    {selected.instances.map(inst => (
                      <li key={inst.qualifiedId}
                          style={{ padding: "6px 0", borderTop: "1px solid rgba(255,255,255,0.05)" }}>
                        <div className="mono" style={{ fontSize: 12, opacity: 0.7 }}>{inst.qualifiedId}</div>
                        <div className="mono" style={{ fontSize: 12, marginTop: 2, opacity: 0.85 }}>
                          runs {inst.stats.runs} · avgRounds {inst.stats.avgRounds.toFixed(1)} · decisionRate {(inst.stats.decisionRate * 100).toFixed(0)}%
                        </div>
                      </li>
                    ))}
                  </ul>
                </details>
              </div>
            )}

            <div className="detail-section">
              <div className="detail-label mono">Skills</div>
              <div className="skill-chips">{selected.skills.map(s => <span key={s} className="skill-chip">{s}</span>)}</div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Last 12 runs</div>
              <div className="spark-row">
                {[0.3, 0.5, 0.8, 0.4, 0.6, 0.9, 0.7, 0.5, 0.8, 0.4, 0.7, 0.9].map((v, i) => (
                  <div key={i} className="spark-bar" style={{ height: `${v * 100}%`, background: selected.color }}/>
                ))}
              </div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Statistics</div>
              <div className="detail-stats-grid">
                <div><div className="mono muted" style={{ fontSize: 10 }}>RUNS</div><div className="big mono">{selected.stats.runs}</div></div>
                <div><div className="mono muted" style={{ fontSize: 10 }}>AVG ROUNDS</div><div className="big mono">{selected.stats.avgRounds}</div></div>
                <div><div className="mono muted" style={{ fontSize: 10 }}>DECISION</div><div className="big mono">{Math.round(selected.stats.decisionRate * 100)}%</div></div>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
