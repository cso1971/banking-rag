import { useMemo, useState } from "react";
import Icon from "@/features/icons/Icon";
import { AgentBadge, SpeakersStack } from "@/features/icons/AgentGlyph";
import { useModels } from "@/lib/hooks/useCatalog";
import type { Model } from "@/lib/api";

export default function Models() {
  const models = useModels() ?? [];
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const selected: Model | null = models.find(m => m.id === selectedId) ?? models[0] ?? null;

  const groups = useMemo(() => {
    const acc: Record<string, Model[]> = {};
    for (const m of models) (acc[m.group] ||= []).push(m);
    return acc;
  }, [models]);

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Library</div>
          <h1 className="page-title">Council Models</h1>
          <p className="page-lede">Pick a deliberation pattern. Each model defines who speaks, in what order, and how a decision lands.</p>
        </div>
        <div className="page-actions">
          <button className="btn-ghost"><Icon name="plus" size={13}/> New model</button>
        </div>
      </div>

      <div className="models-layout">
        <div className="models-grid">
          {Object.entries(groups).map(([group, items]) => (
            <div key={group}>
              <div className="models-group-label mono">{group}</div>
              <div className="models-group-cards">
                {items.map(m => (
                  <button key={m.id}
                    className={"model-card" + (selected?.id === m.id ? " selected" : "")}
                    onClick={() => setSelectedId(m.id)}>
                    <div className="model-card-top">
                      <span className="model-pattern mono">{m.pattern}</span>
                      {selected?.id === m.id ? <Icon name="check" size={14} style={{ color: "var(--accent)" }}/> : <Icon name="arrow" size={13}/>}
                    </div>
                    <div className="model-card-name">{m.name}</div>
                    <div className="model-card-desc">{m.desc}</div>
                    <div className="model-card-agents"><SpeakersStack agents={m.agents} size={16}/></div>
                    <div className="model-card-foot">
                      <span className="mono">{m.runs} runs</span>
                      <span className="spacer"/>
                      <span className="mono">{m.outcomes.length} outcomes</span>
                    </div>
                  </button>
                ))}
              </div>
            </div>
          ))}
        </div>

        {selected && (
          <div className="model-detail">
            <div className="model-detail-head">
              <div>
                <span className="model-pattern mono">{selected.pattern}</span>
                <div className="model-detail-name">{selected.name}</div>
              </div>
              <button className="btn-primary"><Icon name="sparkle" size={13}/> Use</button>
            </div>
            <div className="model-detail-desc">{selected.detail}</div>

            <div className="detail-section">
              <div className="detail-label mono">Speakers ({selected.agents.length})</div>
              <div className="detail-teammates">
                {selected.agents.map(id => (
                  <div key={id} className="teammate-row">
                    <AgentBadge id={id} size={18} showName/>
                  </div>
                ))}
              </div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Possible outcomes</div>
              <div className="detail-outcomes">
                {selected.outcomes.map(o => <span key={o} className="outcome-pill">{o}</span>)}
              </div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Config path</div>
              <div className="detail-config mono">{selected.configPath}</div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Usage</div>
              <div className="detail-stats">
                <span>Runs this quarter</span>
                <span className="mono"><b>{selected.runs}</b></span>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
