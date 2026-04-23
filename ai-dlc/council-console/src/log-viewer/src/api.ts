import { useQuery } from "@tanstack/react-query";

const BASE_URL =
  import.meta.env.VITE_WEBHOOK_URL ?? "";

export type SessionStatus =
  | "running"
  | "decision"
  | "rejection"
  | "escalation"
  | "completed"
  | "error";

export interface SessionMeta {
  sessionId: string;
  issueIid?: number;
  issueTitle?: string;
  topic: string;
  status: SessionStatus;
  startedAt: string;
  finishedAt: string | null;
  resultSummary?: string | null;
  lineCount?: number;
}

export interface LogLine {
  ts: string;
  text: string;
}

export interface SessionFull extends Omit<SessionMeta, "lineCount"> {
  lines: LogLine[];
}

async function fetchJson<T>(path: string): Promise<T> {
  const res = await fetch(`${BASE_URL}${path}`);
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export function useSessions() {
  return useQuery<SessionMeta[]>({
    queryKey: ["sessions"],
    queryFn: () => fetchJson("/sessions"),
    refetchInterval: 5000,
  });
}

export function useSession(sessionId: string | null) {
  return useQuery<SessionFull>({
    queryKey: ["session", sessionId],
    queryFn: () => fetchJson(`/sessions/${sessionId}`),
    enabled: sessionId !== null,
  });
}

export async function stopSession(sessionId: string): Promise<void> {
  const res = await fetch(`${BASE_URL}/sessions/${sessionId}/stop`, {
    method: "POST",
  });
  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    throw new Error(body.error || `HTTP ${res.status}`);
  }
}

export function wsUrl(sessionId: string): string {
  const base = BASE_URL ||
    `${window.location.protocol.replace("http", "ws")}//${window.location.host}`;
  const ws = base.replace(/^http/, "ws");
  return `${ws}/sessions/${sessionId}/stream`;
}
