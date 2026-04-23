import { useNavigate } from "react-router-dom";
import { useEffect, useState } from "react";
import Icon from "@/features/icons/Icon";
import { AgentBadge, AgentGlyph, SpeakersStack } from "@/features/icons/AgentGlyph";
import OutcomePill from "@/features/icons/OutcomePill";
import { useActiveRuns, useRuns } from "@/lib/hooks/useRuns";
import { useAgents, useModels } from "@/lib/hooks/useCatalog";
import { api } from "@/lib/api";
import type { RunSummary, StatsOverview } from "@/lib/api";
import { formatDuration, formatRelative } from "@/lib/utils/format";

export default function Dashboard() {
  const nav = useNavigate();
  const active = useActiveRuns() ?? [];
  const { data: recentAll } = useRuns();
  const recent = (recentAll ?? []).filter(r => r.outcome !== "running").slice(0, 6);
  const agents = useAgents();
  const models = useModels();
  const [stats, setStats] = useState<StatsOverview | null>(null);
  useEffect(() => { api.getStatsOverview().then(setStats); }, []);

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Overview</div>
          <h1 className="page-title">Good morning, Simone.</h1>
          <p className="page-lede">{active.length} {active.length === 1 ? "council is" : "councils are"} deliberating right now. {stats?.runsThisWeek.value ?? "—"} runs this week.</p>
        </div>
        <div className="page-actions">
          <button className="btn-ghost" onClick={() => nav("/history")}><Icon name="history" size={14}/> History</button>
          <button className="btn-primary btn-lg" onClick={() => nav("/new")}><Icon name="plus" size={14}/> New Run</button>
        </div>
      </div>

      <div className="stats-grid">
        <StatCard label="Runs this week" value={String(stats?.runsThisWeek.value ?? "—")} delta={stats ? `${stats.runsThisWeek.delta} vs last week` : ""}/>
        <StatCard label="Decision rate" value={stats ? `${Math.round(stats.decisionRate.value * 100)}%` : "—"} delta={stats ? `of ${stats.decisionRate.of} non-running runs` : ""}/>
        <StatCard label="Avg rounds" value={String(stats?.avgRounds.value ?? "—")} delta={stats ? `p95 ${stats.avgRounds.p95} rounds` : ""}/>
        <StatCard label="Median time to outcome" value={formatDuration(stats?.medianTimeToOutcomeMs.value ?? null)} delta={stats ? `${stats.medianTimeToOutcomeMs.deltaMs > 0 ? "+" : ""}${Math.round(stats.medianTimeToOutcomeMs.deltaMs / 1000)}s vs last week` : ""}/>
      </div>

      <div className="section">
        <div className="section-head">
          <div className="section-title">Active now <span className="section-count">{active.length}</span></div>
          <button className="link-btn" onClick={() => nav("/runs")}>View all <Icon name="chevron" size={12}/></button>
        </div>
        <div className="active-grid">
          {active.map(r => <ActiveRunCard key={r.id} run={r} onClick={() => nav(`/runs/${r.id}`)}/>)}
        </div>
      </div>

      <div className="two-col">
        <div className="section">
          <div className="section-head">
            <div className="section-title">Recent outcomes</div>
            <button className="link-btn" onClick={() => nav("/history")}>All history <Icon name="chevron" size={12}/></button>
          </div>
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

        <div className="section">
          <div className="section-head">
            <div className="section-title">Most-used models</div>
            <button className="link-btn" onClick={() => nav("/models")}>All models <Icon name="chevron" size={12}/></button>
          </div>
          <div className="model-list">
            {(models ?? []).slice(0, 5).map(m => (
              <button key={m.id} className="model-row" onClick={() => nav("/models")}>
                <span className="model-row-pattern mono">{m.pattern}</span>
                <div>
                  <div className="model-row-name">{m.name}</div>
                  <div className="model-row-desc">{m.desc}</div>
                </div>
                <div className="model-row-runs mono">{m.runs} runs</div>
              </button>
            ))}
          </div>
        </div>
      </div>

      <div className="section">
        <div className="section-head">
          <div className="section-title">Your council</div>
          <button className="link-btn" onClick={() => nav("/agents")}>Agent roster <Icon name="chevron" size={12}/></button>
        </div>
        <div className="agent-strip">
          {(agents ?? []).slice(0, 4).map(a => (
            <button key={a.id} className="agent-card" onClick={() => nav("/agents")}>
              <div className="agent-card-glyph" style={{ borderColor: a.color + "55", background: a.color + "10" }}>
                <AgentGlyph agent={a} size={28}/>
              </div>
              <div className="agent-card-name">{a.name}</div>
              <div className="agent-card-role">{a.role}</div>
              <div className="agent-card-stats mono">{a.stats.runs} runs · {Math.round(a.stats.decisionRate * 100)}% to decision</div>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}

function StatCard({ label, value, delta }: { label: string; value: string; delta: string }) {
  return (
    <div className="stat-card">
      <div className="stat-label mono">{label}</div>
      <div className="stat-value">{value}</div>
      <div className="stat-delta">{delta}</div>
    </div>
  );
}

export function ActiveRunCard({ run, onClick }: { run: RunSummary; onClick: () => void }) {
  return (
    <button className="active-card" onClick={onClick}>
      <div className="active-card-top">
        <OutcomePill outcome="running"/>
        <span className="active-card-meta mono muted">{formatRelative(run.startedAt)}</span>
      </div>
      <div className="active-card-topic">{run.topic}</div>
      <div className="active-card-speakers"><SpeakersStack agents={run.agents} size={18}/></div>
      <div className="active-card-foot">
        <span className="mono muted">{run.modelName}</span>
        <span className="dot-sep"/>
        <span className="ghost-chip"><Icon name="activity" size={11}/> Round {run.rounds}</span>
        <span className="spacer"/>
        <span className="mono muted">{run.id}</span>
      </div>
    </button>
  );
}
