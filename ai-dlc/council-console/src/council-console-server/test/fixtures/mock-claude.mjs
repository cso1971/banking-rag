#!/usr/bin/env node

/**
 * Mock Claude CLI for council-console-server tests.
 *
 * Reads composed prompt from stdin, emits a sequence of Claude stream-json
 * events to stdout (Coordinator + one teammate + result), optionally writes
 * a decision.md file to the log directory extracted from the prompt, then
 * exits 0.
 *
 * No external dependencies — only Node.js built-ins.
 */

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

function emit(event) {
  process.stdout.write(JSON.stringify(event) + "\n");
}

async function readStdin() {
  const chunks = [];
  for await (const chunk of process.stdin) {
    chunks.push(chunk);
  }
  return Buffer.concat(chunks).toString("utf-8");
}

/**
 * Extract the log directory path from the composed prompt.
 * The prompt-composer writes:  `- **Log directory**: <logDir>/<topicSlug>/`
 */
function extractLogDir(prompt) {
  const match = prompt.match(/\*\*Log directory\*\*:\s*(.+?)\/\s*$/m);
  if (!match) return null;
  return match[1];
}

async function main() {
  let prompt;
  try {
    prompt = await readStdin();
  } catch (err) {
    emit({ type: "error", error: `Failed to read stdin: ${err.message}` });
    process.exit(1);
  }

  emit({
    type: "assistant",
    message: {
      content: [
        {
          type: "text",
          text: "## Coordinator\nStarting deliberation on the topic. Spawning teammates now.",
        },
      ],
    },
  });

  emit({
    type: "assistant",
    message: {
      content: [
        {
          type: "text",
          text: "## TestAgent — Round 1 Response\n\n**Vote**: APPROVE\n\n**Reasoning**:\nThe proposal is sound and well-structured.\n\n**Details**:\nNo objections. Ready to proceed.",
        },
      ],
    },
  });

  const logDirPath = extractLogDir(prompt);
  if (logDirPath) {
    try {
      mkdirSync(logDirPath, { recursive: true });
      const decisionContent = [
        "# Decision — Test Topic",
        "",
        "**Reached at**: Round 1",
        '**Participants**: TestAgent (APPROVE)',
        "",
        "## Agreed Proposal",
        "",
        "The council unanimously approved the test proposal.",
        "",
      ].join("\n");
      writeFileSync(resolve(logDirPath, "decision.md"), decisionContent, "utf-8");
    } catch {
      // Best-effort; integration test will verify file presence separately.
    }
  }

  emit({
    type: "result",
    result: "Deliberation complete. Decision written.",
  });
}

main().catch((err) => {
  emit({ type: "error", error: err.message });
  process.exit(1);
});
