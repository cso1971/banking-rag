import { describe, it, expect, beforeAll, afterAll, vi } from "vitest";
import { mkdirSync, writeFileSync, rmSync } from "node:fs";
import { resolve } from "node:path";
import { tmpdir } from "node:os";
import { randomUUID } from "node:crypto";

vi.mock("../../src/council-run.js", () => ({
  startCouncilRun: vi.fn().mockResolvedValue(undefined),
}));

const { buildApp } = await import("../../src/server.js");
const { runManager } = await import("../../src/run-manager.js");

const TEST_CONFIG_PATH =
  "src/council-console-server/test/fixtures/test-council.config.json";

describe("HTTP Contract Tests", () => {
  let app: Awaited<ReturnType<typeof buildApp>>;
  let baseUrl: string;

  beforeAll(async () => {
    app = await buildApp();
    app.log.level = "silent";
    await app.listen({ port: 0 });
    const addr = app.server.address();
    const port = typeof addr === "object" && addr ? addr.port : 0;
    baseUrl = `http://localhost:${port}`;
  });

  afterAll(async () => {
    await app.close();
  });

  // ── GET /health ──────────────────────────────────────────────────────

  describe("GET /health", () => {
    it("returns 200 with { status: 'ok' }", async () => {
      const res = await fetch(`${baseUrl}/health`);
      expect(res.status).toBe(200);
      expect(await res.json()).toEqual({ status: "ok" });
    });
  });

  // ── GET /council/runs (tested before /start so the map is empty) ────

  describe("GET /council/runs", () => {
    it("returns 200 with empty array when no runs exist", async () => {
      const res = await fetch(`${baseUrl}/council/runs`);
      expect(res.status).toBe(200);
      expect(await res.json()).toEqual([]);
    });

    it("returns sorted RunMeta[] when runs exist", async () => {
      const run1 = runManager.createRun("first topic", ["Coordinator"]);
      await new Promise((r) => setTimeout(r, 15));
      const run2 = runManager.createRun("second topic", ["Coordinator"]);

      const res = await fetch(`${baseUrl}/council/runs`);
      expect(res.status).toBe(200);
      const body = (await res.json()) as Array<Record<string, unknown>>;
      expect(body.length).toBeGreaterThanOrEqual(2);

      const entry = body[0];
      expect(entry).toHaveProperty("runId");
      expect(entry).toHaveProperty("topic");
      expect(entry).toHaveProperty("status");
      expect(entry).toHaveProperty("startedAt");
      expect(entry).toHaveProperty("finishedAt");

      const idx1 = body.findIndex((r) => r.runId === run1.runId);
      const idx2 = body.findIndex((r) => r.runId === run2.runId);
      expect(idx2).toBeLessThan(idx1);
    });
  });

  // ── POST /council/start ─────────────────────────────────────────────

  describe("POST /council/start", () => {
    it("returns 201 with runId, streamUrl, speakers", async () => {
      const res = await fetch(`${baseUrl}/council/start`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ topic: "test topic", configPath: TEST_CONFIG_PATH }),
      });
      expect(res.status).toBe(201);
      const body = (await res.json()) as Record<string, unknown>;
      expect(body.runId).toMatch(/^[0-9a-f-]{36}$/);
      expect(body.streamUrl).toMatch(/^\/council\/stream\//);
      expect(body.speakers).toEqual(["Coordinator", "TestAgent"]);
    });

    it("returns 400 when topic is missing", async () => {
      const res = await fetch(`${baseUrl}/council/start`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({}),
      });
      expect(res.status).toBe(400);
      expect(await res.json()).toEqual({ error: "topic is required and non-empty" });
    });

    it("returns 400 when topic is whitespace-only", async () => {
      const res = await fetch(`${baseUrl}/council/start`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ topic: "   " }),
      });
      expect(res.status).toBe(400);
      expect(await res.json()).toEqual({ error: "topic is required and non-empty" });
    });

    it("returns 400 when configPath is invalid", async () => {
      const res = await fetch(`${baseUrl}/council/start`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ topic: "test", configPath: "nonexistent/council.config.json" }),
      });
      expect(res.status).toBe(400);
      const body = (await res.json()) as Record<string, unknown>;
      expect(body.error).toMatch(/^Config:/);
    });
  });

  // ── POST /council/run/:runId/agent-log ──────────────────────────────

  describe("POST /council/run/:runId/agent-log", () => {
    let runId: string;
    let speakers: string[];

    beforeAll(async () => {
      const res = await fetch(`${baseUrl}/council/start`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ topic: "agent-log test", configPath: TEST_CONFIG_PATH }),
      });
      const body = (await res.json()) as { runId: string; speakers: string[] };
      runId = body.runId;
      speakers = body.speakers;
    });

    it("returns 202 for valid agent and text", async () => {
      const res = await fetch(`${baseUrl}/council/run/${runId}/agent-log`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ agent: speakers[0], text: "Hello from test" }),
      });
      expect(res.status).toBe(202);
      expect(await res.json()).toEqual({ status: "accepted" });
    });

    it("returns 404 for unknown runId", async () => {
      const res = await fetch(`${baseUrl}/council/run/${randomUUID()}/agent-log`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ agent: "Coordinator", text: "test" }),
      });
      expect(res.status).toBe(404);
      expect(await res.json()).toEqual({ error: "run not found" });
    });

    it("returns 400 when agent is missing", async () => {
      const res = await fetch(`${baseUrl}/council/run/${runId}/agent-log`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ text: "test" }),
      });
      expect(res.status).toBe(400);
      expect(await res.json()).toEqual({ error: "agent and text are required" });
    });

    it("returns 400 when text is missing", async () => {
      const res = await fetch(`${baseUrl}/council/run/${runId}/agent-log`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ agent: speakers[0] }),
      });
      expect(res.status).toBe(400);
      expect(await res.json()).toEqual({ error: "agent and text are required" });
    });

    it("returns 400 when agent not in whitelist", async () => {
      const res = await fetch(`${baseUrl}/council/run/${runId}/agent-log`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ agent: "NotAllowedAgent", text: "test" }),
      });
      expect(res.status).toBe(400);
      expect(await res.json()).toEqual({ error: "agent not in whitelist" });
    });

    it("returns 409 when run is not running", async () => {
      const run = runManager.getRun(runId)!;
      run.finish("completed");

      const res = await fetch(`${baseUrl}/council/run/${runId}/agent-log`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ agent: speakers[0], text: "test" }),
      });
      expect(res.status).toBe(409);
      expect(await res.json()).toEqual({ error: "run is not running" });
    });
  });

  // ── GET /council/run/:runId/result ──────────────────────────────────

  describe("GET /council/run/:runId/result", () => {
    let tmpDir: string;

    beforeAll(() => {
      tmpDir = resolve(tmpdir(), `council-test-${randomUUID()}`);
      mkdirSync(tmpDir, { recursive: true });
    });

    afterAll(() => {
      rmSync(tmpDir, { recursive: true, force: true });
    });

    it("returns 200 with outcome, mainFile, rounds", async () => {
      const run = runManager.createRun("result test", ["Coordinator"]);
      const slug = "result-test";
      const logDir = resolve(tmpDir, slug);
      mkdirSync(logDir, { recursive: true });
      writeFileSync(resolve(logDir, "decision.md"), "# Decision\n\nTest.", "utf-8");
      writeFileSync(resolve(logDir, "round-1.md"), "# Round 1\n\nContent.", "utf-8");
      run.setCouncilLogInfo(slug, tmpDir);
      run.finish("decision");

      const res = await fetch(`${baseUrl}/council/run/${run.runId}/result`);
      expect(res.status).toBe(200);
      const body = (await res.json()) as Record<string, unknown>;
      expect(body.outcome).toBe("decision");
      expect(body.mainFile).toEqual({
        name: "decision.md",
        content: "# Decision\n\nTest.",
      });
      expect(body.rounds).toEqual([
        { name: "round-1.md", content: "# Round 1\n\nContent." },
      ]);
    });

    it("returns 404 for unknown runId", async () => {
      const res = await fetch(`${baseUrl}/council/run/${randomUUID()}/result`);
      expect(res.status).toBe(404);
      expect(await res.json()).toEqual({ error: "run not found" });
    });

    it("returns 404 when run has no council log info", async () => {
      const run = runManager.createRun("no-log-info test", ["Coordinator"]);
      run.finish("completed");

      const res = await fetch(`${baseUrl}/council/run/${run.runId}/result`);
      expect(res.status).toBe(404);
      expect(await res.json()).toEqual({ error: "run has no council log info" });
    });

    it("returns 409 when run is still running", async () => {
      const run = runManager.createRun("still-running test", ["Coordinator"]);
      run.setCouncilLogInfo("some-slug", tmpDir);

      const res = await fetch(`${baseUrl}/council/run/${run.runId}/result`);
      expect(res.status).toBe(409);
      expect(await res.json()).toEqual({ error: "run still running" });
    });

    it("returns 404 when council log directory not found", async () => {
      const run = runManager.createRun("no-dir test", ["Coordinator"]);
      run.setCouncilLogInfo("nonexistent-slug", tmpDir);
      run.finish("completed");

      const res = await fetch(`${baseUrl}/council/run/${run.runId}/result`);
      expect(res.status).toBe(404);
      expect(await res.json()).toEqual({ error: "council log directory not found" });
    });

    it("returns 404 when no main result file found", async () => {
      const run = runManager.createRun("no-main test", ["Coordinator"]);
      const slug = `no-main-${randomUUID()}`;
      const logDir = resolve(tmpDir, slug);
      mkdirSync(logDir, { recursive: true });
      writeFileSync(resolve(logDir, "round-1.md"), "# Round 1", "utf-8");
      run.setCouncilLogInfo(slug, tmpDir);
      run.finish("completed");

      const res = await fetch(`${baseUrl}/council/run/${run.runId}/result`);
      expect(res.status).toBe(404);
      expect(await res.json()).toEqual({ error: "no main result file found" });
    });
  });
});
