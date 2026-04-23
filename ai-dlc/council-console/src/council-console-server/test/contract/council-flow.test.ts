import { describe, it, expect, beforeAll, afterAll } from "vitest";
import { WebSocket } from "ws";
import { resolve, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import { rmSync, existsSync } from "node:fs";

const __dirname = dirname(fileURLToPath(import.meta.url));
const FIXTURES_DIR = resolve(__dirname, "..", "fixtures");
const COUNCIL_LOG_DIR = resolve(FIXTURES_DIR, "council-log");

const TEST_CONFIG_PATH =
  "src/council-console-server/test/fixtures/test-council.config.json";

// Prepend fixtures dir to PATH so `claude` resolves to our wrapper
// (claude.cmd on Windows, claude on Unix) instead of the real CLI.
const origPath = process.env.PATH;
process.env.PATH = `${FIXTURES_DIR}${process.platform === "win32" ? ";" : ":"}${origPath}`;

const { buildApp } = await import("../../src/server.js");

// ── Helpers ───────────────────────────────────────────────────────────

function collectUntilDoneOrClose(
  ws: WebSocket,
  timeoutMs = 25_000,
): Promise<Record<string, unknown>[]> {
  return new Promise((resolve, reject) => {
    const messages: Record<string, unknown>[] = [];
    const timer = setTimeout(() => {
      ws.close();
      reject(
        new Error(
          `WebSocket timeout after ${timeoutMs}ms — collected ${messages.length} messages. ` +
            "This likely means the real Claude CLI was invoked instead of mock-claude.",
        ),
      );
    }, timeoutMs);

    ws.on("message", (data: Buffer) => {
      const msg = JSON.parse(data.toString());
      messages.push(msg);
      if (msg.type === "done" || msg.type === "error") {
        clearTimeout(timer);
        ws.close();
      }
    });

    ws.on("close", () => {
      clearTimeout(timer);
      resolve(messages);
    });
  });
}

// ── Tests ─────────────────────────────────────────────────────────────

describe("Full-Flow Integration Test", () => {
  let app: Awaited<ReturnType<typeof buildApp>>;
  let baseUrl: string;
  let wsUrl: string;

  beforeAll(async () => {
    app = await buildApp();
    app.log.level = "silent";
    await app.listen({ port: 0 });
    const addr = app.server.address();
    const port = typeof addr === "object" && addr ? addr.port : 0;
    baseUrl = `http://localhost:${port}`;
    wsUrl = `ws://localhost:${port}`;
  });

  afterAll(async () => {
    process.env.PATH = origPath;
    await app.close();
    if (existsSync(COUNCIL_LOG_DIR)) {
      rmSync(COUNCIL_LOG_DIR, { recursive: true, force: true });
    }
  });

  it("completes full council flow: start → stream → result", async () => {
    const startRes = await fetch(`${baseUrl}/council/start`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        topic: "integration-test",
        configPath: TEST_CONFIG_PATH,
      }),
    });
    expect(startRes.status).toBe(201);

    const startBody = (await startRes.json()) as {
      runId: string;
      streamUrl: string;
      speakers: string[];
    };
    expect(startBody.runId).toMatch(/^[0-9a-f-]{36}$/);
    expect(startBody.streamUrl).toMatch(/^\/council\/stream\//);
    expect(startBody.speakers).toEqual(["Coordinator", "TestAgent"]);

    const { runId } = startBody;

    // Connect WebSocket and collect all messages until done
    const ws = new WebSocket(`${wsUrl}/council/stream/${runId}`);
    const messages = await collectUntilDoneOrClose(ws);

    // Verify line messages exist
    const lineMessages = messages.filter((m) => m.type === "line");
    expect(lineMessages.length).toBeGreaterThanOrEqual(1);

    // Verify at least one Coordinator line
    const coordinatorLines = lineMessages.filter(
      (m) => m.speaker === "Coordinator",
    );
    expect(coordinatorLines.length).toBeGreaterThanOrEqual(1);

    // Verify done message arrives with terminal status
    const doneMsg = messages.find((m) => m.type === "done");
    expect(doneMsg).toBeDefined();
    expect(doneMsg!.status).toBe("decision");
    expect(doneMsg).toHaveProperty("finishedAt");

    // Verify GET /council/run/:runId/result
    const resultRes = await fetch(`${baseUrl}/council/run/${runId}/result`);
    expect(resultRes.status).toBe(200);

    const resultBody = (await resultRes.json()) as {
      outcome: string;
      mainFile: { name: string; content: string };
      rounds: Array<{ name: string; content: string }>;
    };
    expect(resultBody.outcome).toBe("decision");
    expect(resultBody.mainFile.name).toBe("decision.md");
    expect(resultBody.mainFile.content).toContain("Decision");
  });

  it("attributes stream events to correct speakers (Coordinator and TestAgent)", async () => {
    const startRes = await fetch(`${baseUrl}/council/start`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        topic: "speaker-attribution-test",
        configPath: TEST_CONFIG_PATH,
      }),
    });
    expect(startRes.status).toBe(201);
    const { runId } = (await startRes.json()) as { runId: string };

    const ws = new WebSocket(`${wsUrl}/council/stream/${runId}`);
    const messages = await collectUntilDoneOrClose(ws);

    const lineMessages = messages.filter((m) => m.type === "line");

    // mock-claude emits "## Coordinator\n..." and "## TestAgent — Round 1\n..."
    // stream-speaker should attribute these to the correct speakers.
    const coordinatorLines = lineMessages.filter(
      (m) => m.speaker === "Coordinator",
    );
    const testAgentLines = lineMessages.filter(
      (m) => m.speaker === "TestAgent",
    );

    expect(coordinatorLines.length).toBeGreaterThanOrEqual(1);
    expect(testAgentLines.length).toBeGreaterThanOrEqual(1);

    // Verify done message
    const doneMsg = messages.find((m) => m.type === "done");
    expect(doneMsg).toBeDefined();
    expect(doneMsg!.status).toBe("decision");
  });
});
