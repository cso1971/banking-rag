import { useEffect, useState } from "react";
import Icon from "@/features/icons/Icon";
import { api } from "@/lib/api";
import type { Artifact, ArtifactKind, ArtifactSummary } from "@/lib/api";

const kindIcon: Record<ArtifactKind, "check" | "close" | "arrow" | "edit"> = {
  decision: "check", rejection: "close", escalation: "arrow", round: "edit"
};
const kindColor: Record<ArtifactKind, string> = {
  decision: "var(--accent)", rejection: "var(--danger)", escalation: "var(--info)", round: "var(--muted)"
};

export default function Artifacts() {
  const [list, setList] = useState<ArtifactSummary[] | null>(null);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [body, setBody] = useState<Artifact | null>(null);

  useEffect(() => {
    api.listArtifacts().then(arr => {
      setList(arr);
      if (arr[0]) setSelectedId(arr[0].id);
    });
  }, []);

  useEffect(() => {
    if (!selectedId) return;
    api.getArtifact(selectedId).then(setBody);
  }, [selectedId]);

  const selectedSummary = list?.find(f => f.id === selectedId) ?? null;

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Output</div>
          <h1 className="page-title">Artifacts</h1>
          <p className="page-lede">Every council run emits markdown artifacts: decisions, rejections, escalations, round payloads.</p>
        </div>
        <div className="page-actions"><button className="btn-ghost"><Icon name="download" size={13}/> Export all</button></div>
      </div>

      <div className="artifacts-layout">
        <div className="artifacts-list">
          {(list ?? []).map(f => (
            <button key={f.id}
              className={"artifact-row" + (selectedId === f.id ? " selected" : "")}
              onClick={() => setSelectedId(f.id)}>
              <Icon name={kindIcon[f.kind]} size={13}
                    style={{ color: kindColor[f.kind], marginTop: 3 }}/>
              <div>
                <div className="artifact-name mono">{f.name}</div>
                <div className="artifact-topic">{f.topic}</div>
                <div className="artifact-meta mono muted">{f.runId} · {f.size} · {f.time}</div>
              </div>
            </button>
          ))}
        </div>

        {selectedSummary && (
          <div className="artifact-viewer">
            <div className="viewer-head">
              <Icon name="file" size={13} className="muted"/>
              <span className="viewer-path mono">{selectedSummary.path}</span>
              <span className="spacer"/>
              <button className="icon-btn" title="Copy"><Icon name="copy" size={13}/></button>
              <button className="icon-btn" title="Download"><Icon name="download" size={13}/></button>
              <button className="icon-btn" title="Open run"><Icon name="arrow" size={13}/></button>
            </div>
            <pre className="viewer-pre">{body?.body ?? "Loading…"}</pre>
          </div>
        )}
      </div>
    </div>
  );
}
