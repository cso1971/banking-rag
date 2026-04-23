import type { z } from "zod";
import type {
  AgentSchema, ModelSchema, RunSchema, RunSummarySchema, RoundSchema,
  StartRunRequestSchema, LiveEventSchema, ArtifactSchema, ArtifactSummarySchema,
  ChannelSchema, DeliverySchema, TelegramStatusSchema,
  WorkspaceSettingsSchema, StatsOverviewSchema,
  OutcomeEnum, ClaudeModelEnum, ToolKindEnum, AgentShapeEnum,
  ModelGroupEnum, ArtifactKindEnum, ChannelStateEnum
} from "./contracts";

export type Outcome        = z.infer<typeof OutcomeEnum>;
export type ClaudeModel    = z.infer<typeof ClaudeModelEnum>;
export type ToolKind       = z.infer<typeof ToolKindEnum>;
export type AgentShape     = z.infer<typeof AgentShapeEnum>;
export type ModelGroup     = z.infer<typeof ModelGroupEnum>;
export type ArtifactKind   = z.infer<typeof ArtifactKindEnum>;
export type ChannelState   = z.infer<typeof ChannelStateEnum>;

export type Agent             = z.infer<typeof AgentSchema>;
export type Model             = z.infer<typeof ModelSchema>;
export type Round             = z.infer<typeof RoundSchema>;
export type RunSummary        = z.infer<typeof RunSummarySchema>;
export type Run               = z.infer<typeof RunSchema>;
export type StartRunRequest   = z.infer<typeof StartRunRequestSchema>;
export type LiveEvent         = z.infer<typeof LiveEventSchema>;
export type ArtifactSummary   = z.infer<typeof ArtifactSummarySchema>;
export type Artifact          = z.infer<typeof ArtifactSchema>;
export type Channel           = z.infer<typeof ChannelSchema>;
export type Delivery          = z.infer<typeof DeliverySchema>;
export type TelegramStatus    = z.infer<typeof TelegramStatusSchema>;
export type WorkspaceSettings = z.infer<typeof WorkspaceSettingsSchema>;
export type StatsOverview     = z.infer<typeof StatsOverviewSchema>;

/** The shape all adapters (mock + http) must satisfy. */
export interface CouncilApi {
  // runs
  listRuns(params?: { outcome?: Outcome; modelId?: string; q?: string; limit?: number }): Promise<RunSummary[]>;
  listActiveRuns(): Promise<RunSummary[]>;
  getRun(id: string): Promise<Run>;
  startRun(req: StartRunRequest): Promise<Run>;
  cancelRun(id: string): Promise<Run>;
  /** Live SSE subscription. Returns an unsubscribe fn. */
  subscribeToRun(id: string, onEvent: (e: LiveEvent) => void, onError?: (err: unknown) => void): () => void;

  // models & agents
  listModels(): Promise<Model[]>;
  listAgents(): Promise<Agent[]>;

  // artifacts
  listArtifacts(params?: { runId?: string; kind?: ArtifactKind; q?: string }): Promise<ArtifactSummary[]>;
  getArtifact(id: string): Promise<Artifact>;

  // telegram
  telegramStatus(): Promise<TelegramStatus>;
  listChannels(): Promise<Channel[]>;
  listDeliveries(name: string): Promise<Delivery[]>;

  // workspace & stats
  getSettings(): Promise<WorkspaceSettings>;
  updateSettings(patch: Partial<WorkspaceSettings>): Promise<WorkspaceSettings>;
  getStatsOverview(): Promise<StatsOverview>;
}
