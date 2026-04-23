#!/usr/bin/env node
/**
 * Mock `claude` CLI for claude-shim contract tests.
 * Consumes stdin (prompt), emits stream-json lines on stdout, then exits.
 *
 * Modes via SHIM_MOCK_MODE:
 * - (default) "happy" — Coordinator + PA line + result, exit 0
 * - "exit1" — one assistant line, exit 1 (no result)
 */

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

async function main() {
  await readStdin();

  const mode = process.env.SHIM_MOCK_MODE ?? "happy";

  if (mode === "exit1") {
    emit({
      type: "assistant",
      message: {
        content: [{ type: "text", text: "stub before failure" }],
      },
    });
    process.exit(1);
  }

  emit({
    type: "assistant",
    message: {
      content: [
        {
          type: "text",
          text: "## Coordinator\nhello",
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
          text: "## PA — Round 1\n",
        },
      ],
    },
  });

  emit({
    type: "result",
    result: "Complete.",
  });

  process.exit(0);
}

main().catch((err) => {
  emit({ type: "error", error: err.message });
  process.exit(1);
});
