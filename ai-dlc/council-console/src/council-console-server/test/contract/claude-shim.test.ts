import { describe, it, expect } from "vitest";
import { spawn } from "node:child_process";
import { createInterface } from "node:readline";
import { delimiter, resolve, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = dirname(fileURLToPath(import.meta.url));

const SERVER_ROOT = resolve(__dirname, "..", "..");
const PROJECT_ROOT = resolve(__dirname, "..", "..", "..", "..");
const MOCK_BIN = resolve(SERVER_ROOT, "test", "fixtures", "mock-bin");
/** Cwd for launchClaude — must not contain a `claude.cmd` or Windows resolves it before PATH (see mock-bin). */
const SHIM_TEST_CWD = resolve(PROJECT_ROOT, "src", "shared");
const TSX_CLI = resolve(SERVER_ROOT, "node_modules", "tsx", "dist", "cli.mjs");
const SHIM_SCRIPT = resolve(PROJECT_ROOT, "src", "shared", "claude-shim.js");

interface RunResult {
  lines: Record<string, unknown>[];
  exitCode: number;
}

function runShim(
  stdin: string,
  envOverrides: Record<string, string | undefined> = {},
): Promise<RunResult> {
  return new Promise((resolvePromise, reject) => {
    const child = spawn(
      process.execPath,
      [TSX_CLI, SHIM_SCRIPT],
      {
        cwd: PROJECT_ROOT,
        env: {
          ...process.env,
          ...envOverrides,
          PATH: `${MOCK_BIN}${delimiter}${process.env.PATH ?? ""}`,
        },
        stdio: ["pipe", "pipe", "pipe"],
      },
    );

    const lines: Record<string, unknown>[] = [];
    const rl = createInterface({ input: child.stdout, crlfDelay: Infinity });

    rl.on("line", (line) => {
      const trimmed = line.trim();
      if (!trimmed) return;
      try {
        lines.push(JSON.parse(trimmed) as Record<string, unknown>);
      } catch {
        reject(new Error(`Non-JSON stdout line: ${trimmed}`));
      }
    });

    let stderr = "";
    child.stderr?.on("data", (chunk: Buffer) => {
      stderr += chunk.toString();
    });

    child.stdin.write(stdin, "utf-8");
    child.stdin.end();

    child.on("error", reject);
    child.on("close", (code) => {
      if (stderr && code !== 0) {
        // keep stderr available for debugging failed spawns
        void stderr;
      }
      resolvePromise({ lines, exitCode: code ?? 1 });
    });
  });
}

const validBody = () =>
  JSON.stringify({
    prompt: "test prompt",
    model: "mock-model",
    cwd: SHIM_TEST_CWD,
    teammateNames: ["PA"],
  });

describe("claude-shim contract", () => {
  it("valid input → line events with speaker attribution → done exitCode 0", async () => {
    const { lines, exitCode } = await runShim(validBody());
    expect(exitCode).toBe(0);

    const lineMsgs = lines.filter((l) => l.type === "line");
    expect(lineMsgs.length).toBeGreaterThanOrEqual(1);

    const last = lines[lines.length - 1];
    expect(last.type).toBe("done");
    expect(last).toMatchObject({ exitCode: 0 });

    const resultMsg = lines.find((l) => l.type === "result");
    expect(resultMsg).toMatchObject({ type: "result", text: "Complete." });
  });

  it("invalid JSON stdin → error event → exit 1", async () => {
    const { lines, exitCode } = await runShim("not json");
    expect(exitCode).toBe(1);
    const err = lines.find((l) => l.type === "error");
    expect(err).toBeDefined();
    expect(String((err as { message?: unknown }).message)).toContain("Invalid stdin JSON");
  });

  it("missing prompt → error mentioning prompt → exit 1", async () => {
    const { lines, exitCode } = await runShim(
      JSON.stringify({
        model: "m",
        cwd: SHIM_TEST_CWD,
        teammateNames: ["PA"],
      }),
    );
    expect(exitCode).toBe(1);
    const err = lines.find((l) => l.type === "error");
    expect(String((err as { message?: unknown }).message)).toContain("prompt");
  });

  it("missing teammateNames → error → exit 1", async () => {
    const { lines, exitCode } = await runShim(
      JSON.stringify({
        prompt: "x",
        model: "m",
        cwd: SHIM_TEST_CWD,
      }),
    );
    expect(exitCode).toBe(1);
    const err = lines.find((l) => l.type === "error");
    expect(String((err as { message?: unknown }).message)).toContain("teammateNames");
  });

  it('speaker attribution: "## PA — Round 1" → line with speaker PA', async () => {
    const { lines, exitCode } = await runShim(validBody());
    expect(exitCode).toBe(0);

    const paLine = lines.find(
      (l) =>
        l.type === "line" &&
        l.speaker === "PA" &&
        l.text === "## PA — Round 1",
    );
    expect(paLine).toBeDefined();
  });

  it("non-zero exit from mock Claude → done with non-zero exitCode", async () => {
    const { lines, exitCode } = await runShim(validBody(), {
      SHIM_MOCK_MODE: "exit1",
    });
    expect(exitCode).toBe(1);

    const done = lines.find((l) => l.type === "done");
    expect(done).toMatchObject({ type: "done", exitCode: 1 });
  });
});
