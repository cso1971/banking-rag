import { spawn, type ChildProcess } from "node:child_process";
import { createInterface } from "node:readline";
import type { CouncilConfig } from "./config-loader.js";

export interface LaunchOptions {
  prompt: string;
  config: CouncilConfig;
  cwd: string;
  verbose?: boolean;
}

export interface ClaudeStreamEvent {
  type: string;
  [key: string]: unknown;
}

export interface ClaudeResult {
  exitCode: number | null;
  resultEvent: ClaudeStreamEvent | null;
  stderr: string;
  signal: NodeJS.Signals | null;
}

export interface ClaudeProcess {
  child: ChildProcess;
  events: AsyncIterable<ClaudeStreamEvent>;
  result: Promise<ClaudeResult>;
  kill: (signal?: NodeJS.Signals) => void;
}

function buildArgs(options: LaunchOptions): string[] {
  const args = [
    "-p",
    "--output-format",
    "stream-json",
    "--verbose",
    "--model",
    options.config.model,
    "--dangerously-skip-permissions",
  ];

  if (options.config.additionalDirs?.length) {
    args.push("--add-dir", ...options.config.additionalDirs);
  }

  return args;
}

/** Escape one arg for use inside a double-quoted Windows cmd string. */
function escapeArgForWindows(arg: string): string {
  return arg.replace(/"/g, '\\"');
}

/** On Windows, build a single shell command to avoid DEP0190 (args not escaped with shell:true). */
function buildWindowsCommand(args: string[]): string {
  const escaped = args.map((a) => (a.includes(" ") || a.includes('"') ? `"${escapeArgForWindows(a)}"` : a));
  return "claude " + escaped.join(" ");
}

function parseStdoutLine(line: string): ClaudeStreamEvent | null {
  const trimmed = line.trim();
  if (!trimmed) return null;

  try {
    return JSON.parse(trimmed) as ClaudeStreamEvent;
  } catch {
    return null;
  }
}

/**
 * Spawn `claude` CLI with Team Agents enabled and stream-json output.
 *
 * Returns a handle with:
 * - `child`  — the raw ChildProcess
 * - `events` — async iterable of parsed JSON events from stdout
 * - `result` — promise that resolves when the process exits
 * - `kill`   — graceful shutdown helper
 */
export function launchClaude(options: LaunchOptions): ClaudeProcess {
  const args = buildArgs(options);
  const isWindows = process.platform === "win32";

  const spawnOptions: Parameters<typeof spawn>[2] = {
    cwd: options.cwd,
    env: {
      ...process.env,
      CLAUDE_CODE_EXPERIMENTAL_AGENT_TEAMS: "1",
    },
    stdio: ["pipe", "pipe", "pipe"],
  };

  const child = isWindows
    ? spawn(buildWindowsCommand(args), [], { ...spawnOptions, shell: true })
    : spawn("claude", args, { ...spawnOptions, shell: false });

  child.stdin!.end(options.prompt);

  const stderrChunks: string[] = [];
  child.stderr?.on("data", (chunk: Buffer) => {
    stderrChunks.push(chunk.toString());
  });

  let resultEvent: ClaudeStreamEvent | null = null;

  const events: AsyncIterable<ClaudeStreamEvent> = {
    [Symbol.asyncIterator]() {
      const rl = createInterface({ input: child.stdout!, crlfDelay: Infinity });
      const buffer: ClaudeStreamEvent[] = [];
      let done = false;
      let waiting: ((value: IteratorResult<ClaudeStreamEvent>) => void) | null =
        null;

      rl.on("line", (line) => {
        const event = parseStdoutLine(line);
        if (!event) return;

        if (event.type === "result") {
          resultEvent = event;
        }

        if (waiting) {
          const resolve = waiting;
          waiting = null;
          resolve({ value: event, done: false });
        } else {
          buffer.push(event);
        }
      });

      rl.on("close", () => {
        done = true;
        if (waiting) {
          const resolve = waiting;
          waiting = null;
          resolve({ value: undefined as unknown as ClaudeStreamEvent, done: true });
        }
      });

      return {
        next(): Promise<IteratorResult<ClaudeStreamEvent>> {
          if (buffer.length > 0) {
            return Promise.resolve({ value: buffer.shift()!, done: false });
          }
          if (done) {
            return Promise.resolve({
              value: undefined as unknown as ClaudeStreamEvent,
              done: true,
            });
          }
          return new Promise((resolve) => {
            waiting = resolve;
          });
        },
      };
    },
  };

  const result = new Promise<ClaudeResult>((resolve) => {
    child.on("close", (code, signal) => {
      resolve({
        exitCode: code,
        resultEvent,
        stderr: stderrChunks.join(""),
        signal,
      });
    });

    child.on("error", (err) => {
      resolve({
        exitCode: null,
        resultEvent: null,
        stderr: err.message,
        signal: null,
      });
    });
  });

  const kill = (signal: NodeJS.Signals = "SIGTERM") => {
    if (!child.killed) {
      child.kill(signal);
    }
  };

  return { child, events, result, kill };
}
