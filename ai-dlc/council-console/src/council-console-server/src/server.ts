import { resolve, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import { readFileSync, readdirSync, existsSync } from "node:fs";
import dotenv from "dotenv";

// council-console/ root (three levels up from src/council-console-server/src/)
const __dirname = dirname(fileURLToPath(import.meta.url));
const PROJECT_ROOT = resolve(__dirname, "..", "..", "..");

// Load .env from the council-console root so ANTHROPIC_API_KEY is available when we spawn Claude.
dotenv.config({ path: resolve(PROJECT_ROOT, ".env") });

import Fastify from "fastify";
import cors from "@fastify/cors";
import websocket from "@fastify/websocket";
import { WebSocket } from "ws";
import { loadConfig, ConfigError } from "../../shared/config-loader.js";
import { config } from "./config.js";
import { runManager, type RunMessage } from "./run-manager.js";
import { startCouncilRun } from "./council-run.js";

export async function buildApp() {
  const app = Fastify({ logger: true });

  await app.register(cors, { origin: true });
  await app.register(websocket);

  app.get("/health", async () => ({ status: "ok" }));

  app.post<{
    Body: { topic?: string; configPath?: string };
  }>("/council/start", async (request, reply) => {
    const topic = request.body?.topic?.trim();
    if (!topic) {
      return reply.code(400).send({ error: "topic is required and non-empty" });
    }

    const configPath = request.body?.configPath?.trim() || "./council.config.json";
    const resolvedConfigPath = resolve(PROJECT_ROOT, configPath);
    const basePath = dirname(resolvedConfigPath);

    let councilConfig;
    try {
      councilConfig = await loadConfig(resolvedConfigPath);
    } catch (err) {
      const msg = err instanceof ConfigError ? err.message : String(err);
      return reply.code(400).send({ error: `Config: ${msg}` });
    }

    const speakers = [
      "Coordinator",
      ...councilConfig.agents.teammates.map((t) => t.name),
    ];
    const run = runManager.createRun(topic, speakers);

    startCouncilRun(run, topic, councilConfig, basePath).catch((err) => {
      request.log.error(err, "Council run error");
      if (run.status === "running") {
        run.appendLine(
          "Coordinator",
          `[error] ${err instanceof Error ? err.message : String(err)}`,
        );
        run.finish("error");
      }
    });

    return reply.code(201).send({
      runId: run.runId,
      streamUrl: `/council/stream/${run.runId}`,
      speakers,
    });
  });

  app.get("/council/runs", async () => {
    return runManager.listRuns();
  });

  app.post<{
    Params: { runId: string };
    Body: { agent?: string; text?: string; intermediate?: boolean };
  }>("/council/run/:runId/agent-log", async (request, reply) => {
    const { runId } = request.params;
    const run = runManager.getRun(runId);
    if (!run) {
      return reply.code(404).send({ error: "run not found" });
    }
    if (run.status !== "running") {
      return reply.code(409).send({ error: "run is not running" });
    }
    const agent = request.body?.agent?.trim();
    const text = request.body?.text;
    if (!agent || text === undefined || text === null) {
      return reply.code(400).send({ error: "agent and text are required" });
    }
    const textStr = typeof text === "string" ? text : String(text);
    const allowed = run.getSpeakers();
    if (!allowed.includes(agent)) {
      return reply.code(400).send({ error: "agent not in whitelist" });
    }
    run.appendLine(agent, textStr, {
      intermediate: request.body?.intermediate,
    });
    return reply.code(202).send({ status: "accepted" });
  });

  app.get<{ Params: { runId: string } }>(
    "/council/run/:runId/result",
    async (request, reply) => {
      const { runId } = request.params;
      const run = runManager.getRun(runId);
      if (!run) {
        return reply.code(404).send({ error: "run not found" });
      }
      if (!run.topicSlug || !run.logDirPath) {
        return reply.code(404).send({ error: "run has no council log info" });
      }
      if (run.status === "running") {
        return reply.code(409).send({ error: "run still running" });
      }
      const dir = resolve(run.logDirPath, run.topicSlug);
      if (!existsSync(dir)) {
        return reply.code(404).send({ error: "council log directory not found" });
      }
      const files = readdirSync(dir);
      const mainNames = [
        "decision.md",
        "rejection.md",
        "escalation.md",
        "recommendation.md",
        "findings.md",
      ] as const;
      let mainFile: { name: string; content: string } | null = null;
      for (const name of mainNames) {
        if (files.includes(name)) {
          const filePath = resolve(dir, name);
          mainFile = {
            name,
            content: readFileSync(filePath, "utf-8"),
          };
          break;
        }
      }
      if (!mainFile) {
        return reply.code(404).send({ error: "no main result file found" });
      }
      const roundFiles = files
        .filter((f) => /^round-\d+\.md$/.test(f))
        .sort((a, b) => {
          const nA = parseInt(a.replace("round-", "").replace(".md", ""), 10);
          const nB = parseInt(b.replace("round-", "").replace(".md", ""), 10);
          return nA - nB;
        });
      const rounds = roundFiles.map((name) => ({
        name,
        content: readFileSync(resolve(dir, name), "utf-8"),
      }));
      const outcome = mainFile.name.replace(".md", "") as string;
      return reply.send({
        outcome,
        mainFile,
        rounds,
      });
    },
  );

  const streamHandler = (
    socket: WebSocket,
    request: { params: { runId: string } },
  ) => {
    const { runId } = request.params;
    const run = runManager.getRun(runId);

    if (!run) {
      socket.send(
        JSON.stringify({ type: "error", message: "run not found" }),
      );
      socket.close();
      return;
    }

    const subscriber = (msg: RunMessage) => {
      if (socket.readyState === WebSocket.OPEN) {
        try {
          socket.send(JSON.stringify(msg));
        } catch {
          run.unsubscribe(subscriber);
        }
      }
    };

    run.subscribe(subscriber);

    for (const line of run.lines) {
      socket.send(
        JSON.stringify({
          type: "line",
          ts: line.ts,
          speaker: line.speaker,
          text: line.text,
          ...(line.intermediate !== undefined && {
            intermediate: line.intermediate,
          }),
        }),
      );
    }

    if (run.status !== "running") {
      socket.send(
        JSON.stringify({
          type: "done",
          status: run.status,
          finishedAt: run.finishedAt,
        }),
      );
      run.unsubscribe(subscriber);
      socket.close();
      return;
    }

    socket.on("close", () => {
      run.unsubscribe(subscriber);
    });

    socket.on("error", () => {
      run.unsubscribe(subscriber);
    });
  };

  app.get<{ Params: { runId: string } }>(
    "/council/stream/:runId",
    { websocket: true } as object,
    streamHandler as (...args: unknown[]) => void,
  );

  return app;
}

if (!process.env.VITEST) {
  const app = await buildApp();

  try {
    await app.listen({ port: config.port, host: "0.0.0.0" });
    console.log(`Council Console server listening on port ${config.port}`);
  } catch (err) {
    app.log.error(err);
    process.exit(1);
  }
}
