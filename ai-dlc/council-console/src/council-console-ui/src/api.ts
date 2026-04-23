const BASE =
  typeof import.meta.env.VITE_CONSOLE_SERVER_URL === "string" &&
  import.meta.env.VITE_CONSOLE_SERVER_URL
    ? import.meta.env.VITE_CONSOLE_SERVER_URL.replace(/\/$/, "")
    : "";

export function councilStartUrl(): string {
  return `${BASE}/council/start`;
}

export function councilStreamWsUrl(runId: string): string {
  const path = `/council/stream/${runId}`;
  if (BASE) {
    return BASE.replace(/^http/, "ws") + path;
  }
  const protocol = window.location.protocol === "https:" ? "wss:" : "ws:";
  return `${protocol}//${window.location.host}${path}`;
}

export interface StartResponse {
  runId: string;
  streamUrl: string;
  speakers?: string[];
}

export type ClaudeModelId = "opus" | "sonnet" | "haiku";

export interface StartCouncilOptions {
  configPath?: string;
  /** Se impostato, sovrascrive `model` in council.config.json per questa run. */
  model?: ClaudeModelId;
}

export async function startCouncil(topic: string, options?: StartCouncilOptions | string): Promise<StartResponse> {
  const opts: StartCouncilOptions | undefined =
    typeof options === "string" ? { configPath: options } : options;
  const res = await fetch(councilStartUrl(), {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      topic: topic.trim(),
      ...(opts?.configPath?.trim() && { configPath: opts.configPath.trim() }),
      ...(opts?.model && { model: opts.model }),
    }),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error((err as { error?: string }).error ?? "Failed to start council");
  }
  return res.json() as Promise<StartResponse>;
}

export interface LogLine {
  ts: string;
  speaker: string;
  text: string;
  intermediate?: boolean;
}

export type RunStatus =
  | "running"
  | "decision"
  | "rejection"
  | "escalation"
  | "completed"
  | "error";

export type RunOutcome =
  | "decision"
  | "rejection"
  | "escalation"
  | "recommendation"
  | "findings";

export interface RunResult {
  outcome: RunOutcome;
  mainFile: { name: string; content: string };
  rounds: { name: string; content: string }[];
}

export async function getRunResult(runId: string): Promise<RunResult> {
  const url = BASE ? `${BASE}/council/run/${runId}/result` : `/council/run/${runId}/result`;
  const res = await fetch(url);
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error((err as { error?: string }).error ?? "Failed to load result");
  }
  return res.json() as Promise<RunResult>;
}

export interface LogMessage {
  timestamp: string;
  agent: string;
  content: string;
  lineType: string;
  /** Presente per righe stream live (step intermedi). */
  intermediate?: boolean;
}

export interface LogMessagesResponse {
  messages: LogMessage[];
}

export async function getLogMessages(logDirPath: string): Promise<LogMessagesResponse> {
  const url = BASE ? `${BASE}/council/logs/${logDirPath}` : `/council/logs/${logDirPath}`;
  const res = await fetch(url);
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error((err as { error?: string }).error ?? "Failed to load log messages");
  }
  return res.json() as Promise<LogMessagesResponse>;
}
