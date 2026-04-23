#!/usr/bin/env node
// claude-shim.js — Bridge between .NET server and Claude CLI

import { launchClaude } from "./claude-launcher.ts";
import { createStreamSpeaker } from "./stream-speaker.ts";

/**
 * Emit a JSON object to stdout (one object per line).
 */
function emit(obj) {
  process.stdout.write(JSON.stringify(obj) + "\n");
}

/**
 * Validate that all required fields are present in the input.
 */
function validateInput(input) {
  const required = ["prompt", "model", "cwd", "teammateNames"];
  for (const field of required) {
    if (!(field in input)) {
      emit({ type: "error", message: `Missing required field: ${field}` });
      process.exit(1);
    }
  }
  // Validate types
  if (typeof input.prompt !== "string") {
    emit({ type: "error", message: "Field 'prompt' must be a string" });
    process.exit(1);
  }
  if (typeof input.model !== "string") {
    emit({ type: "error", message: "Field 'model' must be a string" });
    process.exit(1);
  }
  if (typeof input.cwd !== "string") {
    emit({ type: "error", message: "Field 'cwd' must be a string" });
    process.exit(1);
  }
  if (!Array.isArray(input.teammateNames)) {
    emit({ type: "error", message: "Field 'teammateNames' must be an array" });
    process.exit(1);
  }
  if (input.additionalDirs !== undefined && !Array.isArray(input.additionalDirs)) {
    emit({ type: "error", message: "Field 'additionalDirs' must be an array if provided" });
    process.exit(1);
  }
}

/**
 * Main entry point.
 */
async function main() {
  try {
    // Read stdin
    const chunks = [];
    for await (const chunk of process.stdin) {
      chunks.push(chunk);
    }
    const raw = Buffer.concat(chunks).toString("utf-8");

    // Parse JSON
    let input;
    try {
      input = JSON.parse(raw);
    } catch (e) {
      emit({
        type: "error",
        message: `Invalid stdin JSON: ${e instanceof Error ? e.message : String(e)}`,
      });
      process.exit(1);
    }

    // Validate required fields
    validateInput(input);

    // Build minimal config object (only fields used by launchClaude's buildArgs)
    const config = {
      model: input.model,
      additionalDirs: input.additionalDirs || [],
      // Other fields aren't used by launchClaude's buildArgs()
      // We need to provide minimal required fields to satisfy the type
      maxRounds: 1,
      teammateMode: "parallel",
      requirePlanApproval: false,
      agents: {
        coordinator: { promptFile: "" },
        teammates: [],
      },
      logDir: "",
    };

    // Launch Claude
    const options = {
      prompt: input.prompt,
      config,
      cwd: input.cwd,
    };

    let claude;
    try {
      claude = launchClaude(options);
    } catch (e) {
      const errorMsg = e instanceof Error ? e.message : String(e);
      emit({
        type: "error",
        message: `Failed to launch Claude: ${errorMsg}`,
      });
      // Emit stderr-like info if available
      if (e instanceof Error && e.stack) {
        emit({
          type: "error",
          message: `Stack: ${e.stack}`,
        });
      }
      process.exit(1);
    }

    // Create stream speaker for attribution
    const speaker = createStreamSpeaker({
      teammateNames: input.teammateNames,
    });

    // Process events
    try {
      for await (const event of claude.events) {
        if (event.type === "assistant") {
          const lines = speaker.processEvent(event);
          for (const line of lines) {
            emit({
              type: "line",
              speaker: line.speaker,
              text: line.text,
            });
          }
        } else if (event.type === "tool_result") {
          let content = event.content;
          if (Array.isArray(content)) {
            content = content
              .filter(
                (b) => typeof b === "object" && b !== null,
              )
              .map((b) => (typeof b === "object" && b !== null && "text" in b ? String(b.text) : "") ?? "")
              .join(" ");
          }
          const text = String(content ?? "").trim();
          if (text) {
            const truncated = text.length > 300 ? text.slice(0, 300) + "…" : text;
            emit({
              type: "tool_result",
              text: truncated,
            });
          }
        } else if (event.type === "result") {
          const resultText = typeof event.result === "string" ? event.result.trim() : undefined;
          if (resultText) {
            emit({
              type: "result",
              text: resultText,
            });
          }
        }
      }
    } catch (e) {
      emit({
        type: "error",
        message: `Error processing events: ${e instanceof Error ? e.message : String(e)}`,
      });
      process.exit(1);
    }

    // Await completion
    const result = await claude.result;

    // If process failed immediately (exitCode null), emit error with stderr
    if (result.exitCode === null && result.stderr) {
      emit({
        type: "error",
        message: `Claude process failed to start: ${result.stderr}`,
      });
    }

    // Emit done event
    emit({
      type: "done",
      exitCode: result.exitCode ?? 1,
      stderr: result.stderr || "",
    });

    // Exit with Claude's exit code
    process.exit(result.exitCode ?? 1);
  } catch (e) {
    emit({
      type: "error",
      message: `Unhandled error: ${e instanceof Error ? e.message : String(e)}`,
    });
    process.exit(1);
  }
}

main();
