/**
 * Real HTTP + SSE adapter. Activated when VITE_API_MODE=http.
 * All responses are validated against the zod schemas in contracts.ts.
 */
import { z } from "zod";
import type { CouncilApi, LiveEvent, StartRunRequest } from "./types";
import {
  RunSummarySchema, RunSchema, ModelSchema, AgentSchema,
  ArtifactSchema, ArtifactSummarySchema, ChannelSchema, DeliverySchema,
  TelegramStatusSchema, WorkspaceSettingsSchema, StatsOverviewSchema,
  LiveEventSchema
} from "./contracts";

const BASE = import.meta.env.VITE_API_BASE_URL ?? "";

async function req<T>(path: string, init: RequestInit, schema: z.ZodType<T>): Promise<T> {
  const res = await fetch(`${BASE}${path}`, {
    ...init,
    headers: { "Content-Type": "application/json", ...(init.headers ?? {}) }
  });
  if (!res.ok) throw new ApiError(res.status, await res.text().catch(() => res.statusText));
  const data = await res.json();
  return schema.parse(data);
}

export class ApiError extends Error {
  constructor(public status: number, public body: string) { super(`HTTP ${status}: ${body}`); }
}

const PagedRunSummarySchema = z.object({
  items: z.array(RunSummarySchema),
  nextCursor: z.string().nullish()
});

export const httpApi: CouncilApi = {
  listRuns: async (p) => {
    const page = await req("/api/runs" + qs(p), { method: "GET" }, PagedRunSummarySchema);
    return page.items;
  },
  listActiveRuns: () => req("/api/runs/active", { method: "GET" }, z.array(RunSummarySchema)),
  getRun: (id) => req(`/api/runs/${encodeURIComponent(id)}`, { method: "GET" }, RunSchema),
  startRun: (body: StartRunRequest) => req("/api/runs", { method: "POST", body: JSON.stringify(body) }, RunSchema),
  cancelRun: (id) => req(`/api/runs/${encodeURIComponent(id)}/cancel`, { method: "POST" }, RunSchema),

  subscribeToRun(id, onEvent, onError) {
    const es = new EventSource(`${BASE}/api/runs/${encodeURIComponent(id)}/events`);
    const handler = (ev: MessageEvent) => {
      try {
        const parsed: LiveEvent = LiveEventSchema.parse(JSON.parse(ev.data));
        onEvent(parsed);
      } catch (err) { onError?.(err); }
    };
    ["status", "thought", "message", "tool", "round", "speaker", "outcome", "heartbeat", "done"]
      .forEach(k => es.addEventListener(k, handler));
    es.onerror = (err) => onError?.(err);
    return () => es.close();
  },

  listModels: () => req("/api/models", { method: "GET" }, z.array(ModelSchema)),
  listAgents: () => req("/api/agents", { method: "GET" }, z.array(AgentSchema)),

  listArtifacts: (p) => req("/api/artifacts" + qs(p), { method: "GET" }, z.array(ArtifactSummarySchema)),
  getArtifact: (id) => req(`/api/artifacts/${encodeURIComponent(id)}`, { method: "GET" }, ArtifactSchema),

  telegramStatus: () => req("/api/telegram/status", { method: "GET" }, TelegramStatusSchema),
  listChannels: () => req("/api/telegram/channels", { method: "GET" }, z.array(ChannelSchema)),
  listDeliveries: (name) => req(`/api/telegram/channels/${encodeURIComponent(name)}/deliveries`, { method: "GET" }, z.array(DeliverySchema)),

  getSettings: () => req("/api/workspace/settings", { method: "GET" }, WorkspaceSettingsSchema),
  updateSettings: (patch) => req("/api/workspace/settings", { method: "PATCH", body: JSON.stringify(patch) }, WorkspaceSettingsSchema),
  getStatsOverview: () => req("/api/stats/overview", { method: "GET" }, StatsOverviewSchema)
};

function qs(p: Record<string, unknown> | undefined): string {
  if (!p) return "";
  const pairs = Object.entries(p).filter(([, v]) => v !== undefined && v !== null && v !== "");
  if (!pairs.length) return "";
  return "?" + pairs.map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`).join("&");
}
