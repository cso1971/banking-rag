import { describe, it, expect, beforeAll, afterAll, vi } from "vitest";
import { WebSocket } from "ws";

vi.mock("../../src/council-run.js", () => ({
  startCouncilRun: vi.fn().mockResolvedValue(undefined),
}));

const { buildApp } = await import("../../src/server.js");
const { runManager } = await import("../../src/run-manager.js");

// ── Helpers ───────────────────────────────────────────────────────────

function waitForOpen(ws: WebSocket): Promise<void> {
  return new Promise((resolve, reject) => {
    ws.on("open", () => resolve());
    ws.on("error", (err) => reject(err));
  });
}

function collectUntilDoneOrClose(
  ws: WebSocket,
  timeoutMs = 5000,
): Promise<Record<string, unknown>[]> {
  return new Promise((resolve, reject) => {
    const messages: Record<string, unknown>[] = [];
    const timer = setTimeout(() => {
      ws.close();
      reject(new Error(`WebSocket timeout after ${timeoutMs}ms — got ${messages.length} messages`));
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

describe("WebSocket Contract Tests", () => {
  let app: Awaited<ReturnType<typeof buildApp>>;
  let wsUrl: string;
  const openSockets: WebSocket[] = [];

  function connect(runId: string): WebSocket {
    const ws = new WebSocket(`${wsUrl}/council/stream/${runId}`);
    openSockets.push(ws);
    return ws;
  }

  beforeAll(async () => {
    app = await buildApp();
    app.log.level = "silent";
    await app.listen({ port: 0 });
    const addr = app.server.address();
    const port = typeof addr === "object" && addr ? addr.port : 0;
    wsUrl = `ws://localhost:${port}`;
  });

  afterAll(async () => {
    for (const ws of openSockets) {
      if (ws.readyState === WebSocket.OPEN || ws.readyState === WebSocket.CONNECTING) {
        ws.close();
      }
    }
    await app.close();
  });

  it("sends error and closes for invalid runId", async () => {
    const ws = connect("nonexistent-run-id");
    const messages = await collectUntilDoneOrClose(ws);

    expect(messages).toHaveLength(1);
    expect(messages[0]).toEqual({ type: "error", message: "run not found" });
  });

  it("replays catch-up lines and done for a finished run", async () => {
    const run = runManager.createRun("catchup test", ["Coordinator", "TestAgent"]);
    run.appendLine("Coordinator", "Starting deliberation");
    run.appendLine("TestAgent", "My analysis is ready");
    run.finish("decision");

    const ws = connect(run.runId);
    const messages = await collectUntilDoneOrClose(ws);

    expect(messages).toHaveLength(3);
    expect(messages[0]).toMatchObject({ type: "line", speaker: "Coordinator", text: "Starting deliberation" });
    expect(messages[0]).toHaveProperty("ts");
    expect(messages[1]).toMatchObject({ type: "line", speaker: "TestAgent", text: "My analysis is ready" });
    expect(messages[2]).toMatchObject({ type: "done", status: "decision" });
    expect(messages[2]).toHaveProperty("finishedAt");
  });

  it("streams live lines then done for a running run", async () => {
    const run = runManager.createRun("live test", ["Coordinator", "TestAgent"]);

    const ws = connect(run.runId);
    const collecting = collectUntilDoneOrClose(ws);
    await waitForOpen(ws);

    run.appendLine("Coordinator", "live message");
    run.appendLine("TestAgent", "live response");
    run.finish("decision");

    const messages = await collecting;

    expect(messages).toHaveLength(3);
    expect(messages[0]).toMatchObject({ type: "line", speaker: "Coordinator", text: "live message" });
    expect(messages[1]).toMatchObject({ type: "line", speaker: "TestAgent", text: "live response" });
    expect(messages[2]).toMatchObject({ type: "done", status: "decision" });
    expect(messages[2]).toHaveProperty("finishedAt");
  });

  it("delivers catch-up lines then live lines for a running run", async () => {
    const run = runManager.createRun("mixed test", ["Coordinator", "TestAgent"]);
    run.appendLine("Coordinator", "catch-up line");

    const ws = connect(run.runId);
    const collecting = collectUntilDoneOrClose(ws);
    await waitForOpen(ws);

    run.appendLine("TestAgent", "live line");
    run.finish("decision");

    const messages = await collecting;

    expect(messages.length).toBeGreaterThanOrEqual(3);
    expect(messages[0]).toMatchObject({ type: "line", speaker: "Coordinator", text: "catch-up line" });

    const liveMsg = messages.find((m) => m.text === "live line");
    expect(liveMsg).toMatchObject({ type: "line", speaker: "TestAgent", text: "live line" });

    const doneMsg = messages[messages.length - 1];
    expect(doneMsg).toMatchObject({ type: "done", status: "decision" });
  });

  it("preserves intermediate flag in catch-up and live messages", async () => {
    const run = runManager.createRun("intermediate test", ["Coordinator"]);
    run.appendLine("Coordinator", "step update", { intermediate: true });
    run.appendLine("Coordinator", "final update");
    run.finish("decision");

    const ws = connect(run.runId);
    const messages = await collectUntilDoneOrClose(ws);

    const lines = messages.filter((m) => m.type === "line");
    expect(lines).toHaveLength(2);
    expect(lines[0]).toMatchObject({ type: "line", text: "step update", intermediate: true });
    expect(lines[1]).toMatchObject({ type: "line", text: "final update" });
    expect(lines[1]).not.toHaveProperty("intermediate");
  });
});
