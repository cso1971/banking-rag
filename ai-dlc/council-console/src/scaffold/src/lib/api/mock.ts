/**
 * Mock adapter — in-memory data that matches the contracts.
 * Used when VITE_API_MODE=mock (default).
 */
import type { CouncilApi, Agent, Model, RunSummary, Run, Artifact, ArtifactSummary,
  Channel, Delivery, TelegramStatus, WorkspaceSettings, StatsOverview, LiveEvent, StartRunRequest } from "./types";

const AGENTS: Agent[] = [
  { id: "coordinator", name: "Coordinator", short: "CO", role: "Orchestrates rounds, sets agenda, enforces decision protocol",
    color: "#ADFA1D", shape: "hexagon", skills: ["orchestration", "synthesis", "agenda-setting", "consensus"],
    prompt: "You are the Coordinator of a technical council. Scope the topic, invite speakers, synthesize, drive to decision.",
    stats: { runs: 127, avgRounds: 2.8, decisionRate: 0.71 },
    instances: [
      { councilModelId: "hub-spoke", qualifiedId: "hub-spoke/coordinator",
        prompt: "You are the Coordinator of a technical council. Scope the topic, invite speakers, synthesize, drive to decision.",
        stats: { runs: 84, avgRounds: 2.6, decisionRate: 0.74 } },
      { councilModelId: "plan-review", qualifiedId: "plan-review/coordinator",
        prompt: "You are the Coordinator for a Plan & Review council. Hand the floor to the Architect first, then peers; land the decision.",
        stats: { runs: 43, avgRounds: 3.1, decisionRate: 0.66 } }
    ] },
  { id: "analyst", name: "Product Analyst", short: "PA", role: "User impact, metrics, market framing and risk modeling",
    color: "#7C8CFF", shape: "square", skills: ["user-research", "metrics", "framing", "risk"],
    prompt: "You are the Product Analyst. Evaluate proposals against user impact, metrics, market positioning.",
    stats: { runs: 127, avgRounds: 2.8, decisionRate: 0.64 },
    instances: [
      { councilModelId: "hub-spoke", qualifiedId: "hub-spoke/analyst",
        prompt: "You are the Product Analyst. Evaluate proposals against user impact, metrics, market positioning.",
        stats: { runs: 84, avgRounds: 2.6, decisionRate: 0.68 } },
      { councilModelId: "triple-check", qualifiedId: "triple-check/analyst",
        prompt: "You are an independent Product Analyst reviewer. Reach your verdict without talking to peers.",
        stats: { runs: 29, avgRounds: 1.0, decisionRate: 0.58 } }
    ] },
  { id: "architect", name: "Architect", short: "AR", role: "System design, tradeoffs, boundaries, failure modes",
    color: "#F5A524", shape: "triangle", skills: ["systems", "tradeoffs", "boundaries", "failure-modes"],
    prompt: "You are the Architect. Think in systems. Be explicit about tradeoffs.",
    stats: { runs: 113, avgRounds: 3.1, decisionRate: 0.58 },
    instances: [
      { councilModelId: "hub-spoke", qualifiedId: "hub-spoke/architect",
        prompt: "You are the Architect. Think in systems. Be explicit about tradeoffs.",
        stats: { runs: 84, avgRounds: 2.9, decisionRate: 0.60 } },
      { councilModelId: "adversarial", qualifiedId: "adversarial/architect",
        prompt: "You are the Architect debating a counterpart. Argue for the design position; concede only on well-formed counter-evidence.",
        stats: { runs: 22, avgRounds: 3.6, decisionRate: 0.50 } },
      { councilModelId: "red-team", qualifiedId: "red-team/architect",
        prompt: "You are the Architect defending the proposal against Red Team. Explain intent, constraints, and hardening options.",
        stats: { runs: 18, avgRounds: 3.2, decisionRate: 0.55 } }
    ] },
  { id: "qa", name: "QA Strategist", short: "QA", role: "Testability, edge cases, verifiability, rollout safety",
    color: "#FF5A5A", shape: "circle", skills: ["testing", "edge-cases", "rollout", "observability"],
    prompt: "You are the QA Strategist. Probe testability, edge cases, observability and rollout safety.",
    stats: { runs: 113, avgRounds: 3.0, decisionRate: 0.52 },
    instances: [
      { councilModelId: "hub-spoke", qualifiedId: "hub-spoke/qa",
        prompt: "You are the QA Strategist. Probe testability, edge cases, observability and rollout safety.",
        stats: { runs: 84, avgRounds: 2.9, decisionRate: 0.54 } },
      { councilModelId: "red-team", qualifiedId: "red-team/qa",
        prompt: "You are Red Team QA. Find the edge cases that will break this proposal in production.",
        stats: { runs: 18, avgRounds: 3.4, decisionRate: 0.44 } }
    ] },
  { id: "security", name: "Security Lead", short: "SL", role: "Threat modeling, auth, data handling, compliance",
    color: "#B57AFF", shape: "diamond", skills: ["threats", "auth", "data-handling", "compliance"],
    prompt: "You are the Security Lead. Threat-model proposals and flag risks.",
    stats: { runs: 42, avgRounds: 2.5, decisionRate: 0.48 },
    instances: [
      { councilModelId: "red-team", qualifiedId: "red-team/security",
        prompt: "You are Red Team Security. Attack the proposal: auth, data handling, blast radius, compliance.",
        stats: { runs: 18, avgRounds: 2.6, decisionRate: 0.44 } },
      { councilModelId: "security-gate", qualifiedId: "security-gate/security",
        prompt: "You are the Security Lead. You hold veto. Require threat-model and mitigations before approval.",
        stats: { runs: 11, avgRounds: 2.3, decisionRate: 0.55 } }
    ] },
  { id: "devex", name: "DX Engineer", short: "DX", role: "Developer experience, tooling surfaces, ergonomics",
    color: "#30D158", shape: "plus", skills: ["tooling", "api-design", "ergonomics", "docs"],
    prompt: "You are the DX Engineer. Optimize developer-facing surfaces.",
    stats: { runs: 36, avgRounds: 2.4, decisionRate: 0.66 },
    instances: [
      { councilModelId: "devex-loop", qualifiedId: "devex-loop/devex",
        prompt: "You are the DX Engineer. Optimize developer-facing surfaces.",
        stats: { runs: 14, avgRounds: 2.3, decisionRate: 0.71 } }
    ] }
];

const MODELS: Model[] = [
  { id: "hub-spoke", name: "Hub & Spoke", pattern: "hub-spoke",
    desc: "Coordinator interviews each specialist in turn, then synthesizes.",
    detail: "Best when the topic is well-scoped. Typically 2-3 rounds, 6-10 min.",
    agents: ["coordinator", "analyst", "architect", "qa"], outcomes: ["decision", "rejection"],
    configPath: "councils/hub-spoke.yaml", runs: 84, group: "Foundational" },
  { id: "plan-review", name: "Plan & Review", pattern: "linear",
    desc: "Architect drafts, peers review; Coordinator lands the decision.",
    detail: "The default for design docs and RFCs.",
    agents: ["architect", "analyst", "qa", "coordinator"], outcomes: ["decision", "rejection", "escalation"],
    configPath: "councils/plan-review.yaml", runs: 51, group: "Foundational" },
  { id: "adversarial", name: "Adversarial Debate", pattern: "adversarial",
    desc: "Two agents argue opposing positions, a third adjudicates.",
    detail: "Good for genuinely contested decisions.",
    agents: ["architect", "qa", "coordinator"], outcomes: ["decision", "escalation"],
    configPath: "councils/adversarial.yaml", runs: 22, group: "Exploratory" },
  { id: "red-team", name: "Red Team", pattern: "adversarial",
    desc: "QA & Security attack the proposal before it ships.",
    detail: "Invoke before launch.",
    agents: ["security", "qa", "architect"], outcomes: ["decision", "rejection"],
    configPath: "councils/red-team.yaml", runs: 18, group: "Exploratory" },
  { id: "triple-check", name: "Triple Check", pattern: "parallel",
    desc: "Three independent reviewers in parallel; majority wins.",
    detail: "Parallel, no cross-talk. Fast.",
    agents: ["analyst", "architect", "qa"], outcomes: ["decision"],
    configPath: "councils/triple-check.yaml", runs: 29, group: "Voting" },
  { id: "bicameral", name: "Bicameral", pattern: "bicameral",
    desc: "Two sub-councils deliberate, then a chair merges.",
    detail: "Expensive, high-signal.",
    agents: ["coordinator", "analyst", "architect", "qa", "devex"],
    outcomes: ["decision", "escalation"],
    configPath: "councils/bicameral.yaml", runs: 9, group: "Voting" },
  { id: "devex-loop", name: "DX Review Loop", pattern: "hub-spoke",
    desc: "DX-led review for SDK, CLI and surface changes.",
    detail: "Tightly scoped to ergonomics.",
    agents: ["devex", "architect", "qa"], outcomes: ["decision", "rejection"],
    configPath: "councils/devex-loop.yaml", runs: 14, group: "Specialist" },
  { id: "security-gate", name: "Security Gate", pattern: "linear",
    desc: "Security Lead must approve; Architect & QA supply context.",
    detail: "Security Lead has veto.",
    agents: ["security", "architect", "qa"], outcomes: ["decision", "rejection"],
    configPath: "councils/security-gate.yaml", runs: 11, group: "Specialist" }
];

const TOPICS = [
  "Migrate event bus from Redis Streams to NATS JetStream for the checkout pipeline",
  "Rewrite webhook retry semantics after the Nov 12 outage",
  "Adopt trunk-based development across the monorepo",
  "Replace custom feature-flag service with LaunchDarkly",
  "Introduce a reads-only replica for the reporting workload",
  "Package the agent SDK as a single CLI, or keep separate SDKs?",
  "Deprecate the legacy /v1 export endpoint in Q2",
  "Move image processing to a dedicated service behind a queue",
  "Enforce OIDC for all internal tooling",
  "Introduce a canary policy for schema migrations",
  "Consolidate observability: OTel everywhere",
  "Dedicated 'lens' for on-call"
];

const RUNS: RunSummary[] = TOPICS.map((topic, i) => {
  const m = MODELS[i % MODELS.length];
  let outcome: RunSummary["outcome"];
  if (i < 2) outcome = "running";
  else if (i % 5 === 0) outcome = "rejection";
  else if (i % 7 === 0) outcome = "escalation";
  else outcome = "decision";
  return {
    id: `run_${String(1024 + i).padStart(4, "0")}`,
    topic, modelId: m.id, modelName: m.name, agents: m.agents, outcome,
    rounds: 1 + ((i * 3) % 4),
    durationMs: outcome === "running" ? null : ((4 + (i * 7) % 11) * 60 + (i * 13) % 60) * 1000,
    startedAt: new Date(Date.now() - i * 3600_000).toISOString(),
    claudeModel: i % 2 === 0 ? "sonnet-4.5" : "opus-4.1",
    artifacts: outcome === "running" ? 0 : 2 + (i % 4),
    author: ["simone", "mara", "tomaso", "ilaria"][i % 4]
  };
});

const LIVE_EVENTS: LiveEvent[] = [
  { kind: "status",  t: "00:02", agentId: "coordinator", text: "Scoping the topic…" },
  { kind: "thought", t: "00:07", agentId: "coordinator", text: "We need durability semantics before anything else." },
  { kind: "message", t: "00:18", agentId: "coordinator", text: "Three questions for the council: (1) ordered delivery per user? (2) rebuild time on consumer lag? (3) JetStream KV vs outbox?" },
  { kind: "tool",    t: "00:52", agentId: "coordinator", toolKind: "read", target: "docs/event-bus/current.md" },
  { kind: "speaker", t: "01:10", agentId: "analyst" },
  { kind: "tool",    t: "01:20", agentId: "analyst", toolKind: "read", target: "metrics/slo/checkout.yaml" },
  { kind: "message", t: "01:34", agentId: "analyst", text: "Order-ack p95 is the lever. 180k events/day at peak, +9% WoW." },
  { kind: "tool",    t: "01:40", agentId: "analyst", toolKind: "write", target: "council/run_1024/analyst-notes.md" },
  { kind: "round",   t: "01:45", n: 1, state: "done", label: "Round 1 · scoping", outcome: "continue" },
  { kind: "round",   t: "01:46", n: 2, state: "active", label: "Round 2 · tradeoffs" },
  { kind: "speaker", t: "01:50", agentId: "architect" },
  { kind: "thought", t: "02:02", agentId: "architect", text: "JetStream gives durable consumers + KV in one box." },
  { kind: "tool",    t: "02:08", agentId: "architect", toolKind: "read", target: "infra/nats/cluster-plan.md" }
];

const ARTIFACTS: Artifact[] = [
  { id: "a_1021_decision", name: "decision.md", path: "council/run_1021/decision.md", kind: "decision", runId: "run_1021",
    topic: "Adopt trunk-based development", size: "4.2 kb", time: "today, 09:48",
    body: "# Decision — trunk-based development\n\n**Outcome:** ✅ Adopted, staged rollout over 6 weeks.\n" },
  { id: "a_1020_rejection", name: "rejection.md", path: "council/run_1020/rejection.md", kind: "rejection", runId: "run_1020",
    topic: "LaunchDarkly migration", size: "2.8 kb", time: "yesterday, 16:14",
    body: "# Rejection — LaunchDarkly migration (as proposed)\n\n**Outcome:** ✗ Not now.\n" },
  { id: "a_1024_round2", name: "round-2-payload.md", path: "council/run_1024/round-2-payload.md", kind: "round", runId: "run_1024",
    topic: "NATS JetStream migration", size: "6.1 kb", time: "2m ago",
    body: "# Round 2 — payload (in progress)\n\n> Live artifact.\n" }
];

const CHANNELS: Channel[] = [
  { name: "@council-decisions", purpose: "Every decision outcome from any council.",
    state: "live", triggers: ["outcome:decision", "outcome:rejection"], subscribers: 14, lastDelivery: "12m ago" },
  { name: "@council-critical", purpose: "Only escalations and rejections.",
    state: "live", triggers: ["outcome:escalation", "outcome:rejection"], subscribers: 6, lastDelivery: "2h ago" },
  { name: "@council-digest", purpose: "Nightly digest.",
    state: "live", triggers: ["schedule:daily 21:00"], subscribers: 22, lastDelivery: "last night" }
];

const DELIVERIES: Delivery[] = [
  { when: "12m ago",  what: "Decision — trunk-based development", outcome: "decision" },
  { when: "2h ago",   what: "Rejection — LaunchDarkly migration", outcome: "rejection" },
  { when: "yesterday", what: "Decision — OIDC for internal tooling", outcome: "decision" }
];

const SETTINGS: WorkspaceSettings = {
  defaults: { claudeModel: "sonnet-4.5", councilModelId: "hub-spoke", maxRounds: 3, autoPostTelegram: true },
  paths: { councilsDir: "~/work/acme/councils", artifactsDir: "~/work/acme/council-runs" },
  flags: { redactSecrets: true, reduceMotion: false },
  appearance: { theme: "dark", density: "comfortable" }
};

const STATS: StatsOverview = {
  runsThisWeek: { value: 12, delta: "+3" },
  decisionRate: { value: 0.71, of: 34 },
  avgRounds: { value: 2.8, p95: 4 },
  medianTimeToOutcomeMs: { value: 432_000, deltaMs: -40_000 }
};

const nap = (ms = 80) => new Promise(r => setTimeout(r, ms));

export const mockApi: CouncilApi = {
  async listRuns(params) {
    await nap();
    return RUNS.filter(r => {
      if (params?.outcome && r.outcome !== params.outcome) return false;
      if (params?.modelId && r.modelId !== params.modelId) return false;
      if (params?.q && !r.topic.toLowerCase().includes(params.q.toLowerCase())) return false;
      return true;
    }).slice(0, params?.limit ?? 100);
  },
  async listActiveRuns() { await nap(); return RUNS.filter(r => r.outcome === "running"); },
  async getRun(id) {
    await nap();
    const summary = RUNS.find(r => r.id === id) ?? RUNS[0];
    const run: Run = {
      ...summary,
      roundsDetail: [
        { n: 1, state: "done", outcome: "continue", label: "Round 1 · scoping" },
        { n: 2, state: "active", outcome: null, label: "Round 2 · tradeoffs" },
        { n: 3, state: "pending", outcome: null, label: "Round 3" }
      ],
      activeSpeaker: "architect",
      endedAt: null
    };
    return run;
  },
  async startRun(req: StartRunRequest) {
    await nap();
    const m = MODELS.find(x => x.id === req.modelId) ?? MODELS[0];
    return {
      id: `run_${Math.floor(Math.random() * 9000 + 1000)}`,
      topic: req.topic, modelId: m.id, modelName: m.name, agents: m.agents,
      outcome: "running", rounds: 1, durationMs: null,
      startedAt: new Date().toISOString(), claudeModel: req.claudeModel,
      artifacts: 0, author: "simone",
      roundsDetail: [{ n: 1, state: "active", label: "Round 1 · scoping" }],
      activeSpeaker: m.agents[0], endedAt: null
    };
  },
  async cancelRun(id) {
    const r = await this.getRun(id);
    return { ...r, outcome: "cancelled", endedAt: new Date().toISOString() };
  },
  subscribeToRun(_id, onEvent) {
    let cancelled = false;
    (async () => {
      for (const e of LIVE_EVENTS) {
        if (cancelled) return;
        await nap(700);
        onEvent(e);
      }
    })();
    return () => { cancelled = true; };
  },

  async listModels() { await nap(); return MODELS; },
  async listAgents() { await nap(); return AGENTS; },

  async listArtifacts(params) {
    await nap();
    return ARTIFACTS.filter(a => {
      if (params?.runId && a.runId !== params.runId) return false;
      if (params?.kind && a.kind !== params.kind) return false;
      if (params?.q && !a.topic.toLowerCase().includes(params.q.toLowerCase())) return false;
      return true;
    }).map(({ body, ...summary }) => summary) as ArtifactSummary[];
  },
  async getArtifact(id) { await nap(); return ARTIFACTS.find(a => a.id === id) ?? ARTIFACTS[0]; },

  async telegramStatus(): Promise<TelegramStatus> {
    await nap();
    return { connected: true, botHandle: "council_console_bot", deliveriesToday: 53, activeChannels: 4 };
  },
  async listChannels() { await nap(); return CHANNELS; },
  async listDeliveries(_name) { await nap(); return DELIVERIES; },

  async getSettings() { await nap(); return SETTINGS; },
  async updateSettings(patch) { await nap(); return { ...SETTINGS, ...patch }; },
  async getStatsOverview() { await nap(); return STATS; }
};
