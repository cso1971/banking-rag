import { randomUUID } from "node:crypto";

export type RunStatus =
  | "running"
  | "decision"
  | "rejection"
  | "escalation"
  | "completed"
  | "error";

export interface LogLine {
  ts: string;
  speaker: string;
  text: string;
  intermediate?: boolean;
}

export interface RunMessage {
  type: "line" | "done";
  ts?: string;
  speaker?: string;
  text?: string;
  intermediate?: boolean;
  status?: RunStatus;
  finishedAt?: string | null;
}

export type Subscriber = (msg: RunMessage) => void;

export interface RunMeta {
  runId: string;
  topic: string;
  status: RunStatus;
  startedAt: string;
  finishedAt: string | null;
}

const DEFAULT_SPEAKERS = [
  "Coordinator",
  "Product Analyst",
  "Architect",
  "QA Strategist",
] as const;

export class Run {
  readonly runId: string;
  readonly topic: string;
  readonly startedAt: string;
  readonly speakers: readonly string[];

  status: RunStatus = "running";
  finishedAt: string | null = null;
  lines: LogLine[] = [];
  topicSlug?: string;
  logDirPath?: string;

  private _subscribers = new Set<Subscriber>();

  constructor(opts: { runId: string; topic: string; speakers?: string[] }) {
    this.runId = opts.runId;
    this.topic = opts.topic;
    this.startedAt = new Date().toISOString();
    this.speakers = opts.speakers?.length
      ? opts.speakers
      : [...DEFAULT_SPEAKERS];
  }

  getSpeakers(): string[] {
    return [...this.speakers];
  }

  setCouncilLogInfo(topicSlug: string, logDirPath: string): void {
    this.topicSlug = topicSlug;
    this.logDirPath = logDirPath;
  }

  subscribe(cb: Subscriber): void {
    this._subscribers.add(cb);
  }

  unsubscribe(cb: Subscriber): void {
    this._subscribers.delete(cb);
  }

  appendLine(
    speaker: string,
    text: string,
    options?: { intermediate?: boolean },
  ): void {
    const ts = new Date().toISOString();
    const intermediate = options?.intermediate;
    const line: LogLine = { ts, speaker, text, ...(intermediate !== undefined && { intermediate }) };
    this.lines.push(line);
    const msg: RunMessage = {
      type: "line",
      ts,
      speaker,
      text,
      ...(intermediate !== undefined && { intermediate }),
    };
    for (const sub of this._subscribers) {
      try {
        sub(msg);
      } catch {
        this._subscribers.delete(sub);
      }
    }
  }

  finish(status: RunStatus): void {
    if (this.status !== "running") return;
    this.status = status;
    this.finishedAt = new Date().toISOString();
    const msg: RunMessage = {
      type: "done",
      status: this.status,
      finishedAt: this.finishedAt,
    };
    for (const sub of this._subscribers) {
      try {
        sub(msg);
      } catch {
        this._subscribers.delete(sub);
      }
    }
  }

  getMeta(): RunMeta {
    return {
      runId: this.runId,
      topic: this.topic,
      status: this.status,
      startedAt: this.startedAt,
      finishedAt: this.finishedAt,
    };
  }
}

const runs = new Map<string, Run>();
const MAX_RUNS = 50;

export const runManager = {
  createRun(topic: string, speakers?: string[]): Run {
    const runId = randomUUID();
    const run = new Run({ runId, topic, speakers });
    runs.set(runId, run);

    if (runs.size > MAX_RUNS) {
      const oldest = [...runs.entries()].sort(
        (a, b) =>
          new Date(a[1].startedAt).getTime() -
          new Date(b[1].startedAt).getTime(),
      )[0];
      if (oldest) runs.delete(oldest[0]);
    }

    return run;
  },

  getRun(runId: string): Run | undefined {
    return runs.get(runId);
  },

  listRuns(): RunMeta[] {
    return [...runs.values()]
      .map((r) => r.getMeta())
      .sort(
        (a, b) =>
          new Date(b.startedAt).getTime() - new Date(a.startedAt).getTime(),
      );
  },
};
