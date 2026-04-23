import { z } from "zod";

/* ------------------------------------------------------------------ *
 * Primitives
 * ------------------------------------------------------------------ */
export const OutcomeEnum = z.enum(["decision", "rejection", "escalation", "running", "cancelled", "completed"]);
export const AgentShapeEnum = z.enum(["hexagon", "square", "triangle", "circle", "diamond", "plus"]);
export const ModelGroupEnum = z.enum(["Foundational", "Exploratory", "Voting", "Specialist"]);
export const ClaudeModelEnum = z.enum(["sonnet-4.5", "opus-4.1", "haiku-4.5"]);
export const ToolKindEnum = z.enum(["read", "write", "exec"]);
export const EventKindEnum = z.enum(["status", "thought", "message", "tool", "round", "speaker", "outcome", "heartbeat", "done"]);

/* ------------------------------------------------------------------ *
 * Agent
 * ------------------------------------------------------------------ */
export const AgentStatsSchema = z.object({
  runs: z.number(),
  avgRounds: z.number(),
  decisionRate: z.number().min(0).max(1)
});

export const AgentInstanceSchema = z.object({
  councilModelId: z.string(),
  qualifiedId: z.string(),
  prompt: z.string(),
  stats: AgentStatsSchema
});

export const AgentSchema = z.object({
  id: z.string(),
  name: z.string(),
  short: z.string(),
  role: z.string(),
  color: z.string(),
  shape: AgentShapeEnum,
  skills: z.array(z.string()),
  prompt: z.string(),
  stats: AgentStatsSchema,
  instances: z.array(AgentInstanceSchema)
});

/* ------------------------------------------------------------------ *
 * Council Model
 * ------------------------------------------------------------------ */
export const ModelSchema = z.object({
  id: z.string(),
  name: z.string(),
  pattern: z.string(),
  desc: z.string(),
  detail: z.string(),
  agents: z.array(z.string()),
  outcomes: z.array(OutcomeEnum),
  configPath: z.string(),
  runs: z.number(),
  group: ModelGroupEnum
});

/* ------------------------------------------------------------------ *
 * Run
 * ------------------------------------------------------------------ */
export const RoundSchema = z.object({
  n: z.number().int().positive(),
  state: z.enum(["pending", "active", "done"]),
  outcome: z.string().nullable().optional(),
  label: z.string()
});

export const RunSummarySchema = z.object({
  id: z.string(),
  topic: z.string(),
  modelId: z.string(),
  modelName: z.string(),
  agents: z.array(z.string()),
  outcome: OutcomeEnum,
  rounds: z.number().int().nonnegative(),
  durationMs: z.number().nullable(),
  startedAt: z.string(),
  claudeModel: ClaudeModelEnum,
  artifacts: z.number().int().nonnegative(),
  author: z.string()
});

export const RunSchema = RunSummarySchema.extend({
  roundsDetail: z.array(RoundSchema),
  activeSpeaker: z.string().nullable(),
  endedAt: z.string().nullable()
});

export const StartRunRequestSchema = z.object({
  topic: z.string().min(1).max(4000),
  modelId: z.string(),
  claudeModel: ClaudeModelEnum,
  maxRounds: z.number().int().min(1).max(8)
});

/* ------------------------------------------------------------------ *
 * Live Events (SSE)
 * ------------------------------------------------------------------ */
const EventBase = z.object({ t: z.string(), id: z.string().optional() });

export const StatusEventSchema   = EventBase.extend({ kind: z.literal("status"),   agentId: z.string(), text: z.string() });
export const ThoughtEventSchema  = EventBase.extend({ kind: z.literal("thought"),  agentId: z.string(), text: z.string() });
export const MessageEventSchema  = EventBase.extend({ kind: z.literal("message"),  agentId: z.string(), text: z.string() });
export const ToolEventSchema     = EventBase.extend({ kind: z.literal("tool"),     agentId: z.string(), toolKind: ToolKindEnum, target: z.string() });
export const RoundEventSchema    = EventBase.extend({ kind: z.literal("round"),    n: z.number(), state: z.enum(["active", "done"]), label: z.string(), outcome: z.string().nullable().optional() });
export const SpeakerEventSchema  = EventBase.extend({ kind: z.literal("speaker"),  agentId: z.string() });
export const OutcomeEventSchema  = EventBase.extend({ kind: z.literal("outcome"),  outcome: OutcomeEnum, summary: z.string(), artifactId: z.string().optional() });
export const HeartbeatSchema     = EventBase.extend({ kind: z.literal("heartbeat") });
export const DoneEventSchema     = EventBase.extend({ kind: z.literal("done") });

export const LiveEventSchema = z.discriminatedUnion("kind", [
  StatusEventSchema, ThoughtEventSchema, MessageEventSchema, ToolEventSchema,
  RoundEventSchema, SpeakerEventSchema, OutcomeEventSchema, HeartbeatSchema, DoneEventSchema
]);

/* ------------------------------------------------------------------ *
 * Artifacts
 * ------------------------------------------------------------------ */
export const ArtifactKindEnum = z.enum(["decision", "rejection", "escalation", "round"]);

export const ArtifactSummarySchema = z.object({
  id: z.string(),
  name: z.string(),
  path: z.string(),
  kind: ArtifactKindEnum,
  runId: z.string(),
  topic: z.string(),
  size: z.string(),
  time: z.string()
});

export const ArtifactSchema = ArtifactSummarySchema.extend({
  body: z.string()
});

/* ------------------------------------------------------------------ *
 * Telegram
 * ------------------------------------------------------------------ */
export const ChannelStateEnum = z.enum(["live", "paused"]);

export const ChannelSchema = z.object({
  name: z.string(),
  purpose: z.string(),
  state: ChannelStateEnum,
  triggers: z.array(z.string()),
  subscribers: z.number().int().nonnegative(),
  lastDelivery: z.string()
});

export const DeliverySchema = z.object({
  when: z.string(),
  what: z.string(),
  outcome: OutcomeEnum
});

export const TelegramStatusSchema = z.object({
  connected: z.boolean(),
  botHandle: z.string().optional(),
  deliveriesToday: z.number().int().nonnegative(),
  activeChannels: z.number().int().nonnegative()
});

/* ------------------------------------------------------------------ *
 * Workspace & Stats
 * ------------------------------------------------------------------ */
export const WorkspaceSettingsSchema = z.object({
  defaults: z.object({
    claudeModel: ClaudeModelEnum,
    councilModelId: z.string(),
    maxRounds: z.number().int().min(1).max(8),
    autoPostTelegram: z.boolean()
  }),
  paths: z.object({ councilsDir: z.string(), artifactsDir: z.string() }),
  flags: z.object({ redactSecrets: z.boolean(), reduceMotion: z.boolean() }),
  appearance: z.object({
    theme: z.enum(["dark", "light", "system"]),
    density: z.enum(["compact", "comfortable"])
  })
});

export const StatsOverviewSchema = z.object({
  runsThisWeek: z.object({ value: z.number(), delta: z.string() }),
  decisionRate: z.object({ value: z.number(), of: z.number() }),
  avgRounds: z.object({ value: z.number(), p95: z.number() }),
  medianTimeToOutcomeMs: z.object({ value: z.number(), deltaMs: z.number() })
});
