import { useAgent, useAgentMap } from "@/lib/hooks/useCatalog";
import type { Agent } from "@/lib/api";

export function AgentGlyph({ agent, size = 22 }: { agent: Agent; size?: number }) {
  const c = agent.color;
  const pad = 4, v = size, cx = v/2, cy = v/2, r = (v - pad*2)/2;
  let shape: JSX.Element | null = null;
  if (agent.shape === "hexagon") {
    const pts = [0,60,120,180,240,300].map(d => {
      const rad = (d - 30) * Math.PI / 180;
      return `${cx + r*Math.cos(rad)},${cy + r*Math.sin(rad)}`;
    }).join(" ");
    shape = <polygon points={pts} fill={c} fillOpacity={0.2} stroke={c} strokeWidth={1.3}/>;
  } else if (agent.shape === "square") {
    shape = <rect x={pad} y={pad} width={v-pad*2} height={v-pad*2} fill={c} fillOpacity={0.2} stroke={c} strokeWidth={1.3} rx={2}/>;
  } else if (agent.shape === "triangle") {
    const h = r * Math.sqrt(3);
    shape = <polygon points={`${cx},${cy-r} ${cx-r*0.9},${cy+h/2.2} ${cx+r*0.9},${cy+h/2.2}`} fill={c} fillOpacity={0.2} stroke={c} strokeWidth={1.3}/>;
  } else if (agent.shape === "circle") {
    shape = <circle cx={cx} cy={cy} r={r} fill={c} fillOpacity={0.2} stroke={c} strokeWidth={1.3}/>;
  } else if (agent.shape === "diamond") {
    shape = <polygon points={`${cx},${cy-r} ${cx+r},${cy} ${cx},${cy+r} ${cx-r},${cy}`} fill={c} fillOpacity={0.2} stroke={c} strokeWidth={1.3}/>;
  } else if (agent.shape === "plus") {
    const w = r * 0.55;
    shape = <g fill={c} fillOpacity={0.2} stroke={c} strokeWidth={1.3}>
      <rect x={cx-w} y={cy-r} width={w*2} height={r*2} rx={1}/>
      <rect x={cx-r} y={cy-w} width={r*2} height={w*2} rx={1}/>
    </g>;
  }
  return <svg width={v} height={v} viewBox={`0 0 ${v} ${v}`}>{shape}</svg>;
}

export function AgentBadge({ id, size = 18, showName = false }: { id: string; size?: number; showName?: boolean }) {
  const agent = useAgent(id);
  if (!agent) return null;
  return (
    <span className="agent-badge" title={agent.name}>
      <span className="agent-glyph-wrap"
            style={{ width: size+6, height: size+6, borderColor: agent.color+"55", background: agent.color+"11" }}>
        <AgentGlyph agent={agent} size={size}/>
      </span>
      {showName && <span className="agent-name">{agent.name}</span>}
    </span>
  );
}

export function SpeakersStack({ agents, size = 18 }: { agents: string[]; size?: number }) {
  const map = useAgentMap();
  if (!map) return null;
  return (
    <span style={{ display: "inline-flex" }}>
      {agents.map((id, i) => {
        const a = map[id];
        if (!a) return null;
        return (
          <span key={id} style={{
            marginLeft: i === 0 ? 0 : -6, background: "var(--surface)", borderRadius: 6,
            padding: 2, border: `1px solid ${a.color}55`, display: "inline-grid",
            placeItems: "center", zIndex: 10 - i
          }}>
            <AgentGlyph agent={a} size={size}/>
          </span>
        );
      })}
    </span>
  );
}
