import { createHash } from "node:crypto";
import { readFile } from "node:fs/promises";
import { resolve } from "node:path";
import type { CouncilConfig, TeammateConfig } from "./config-loader.js";

const MAX_SLUG_LENGTH = 80;

export interface ComposeOptions {
  config: CouncilConfig;
  topic: string;
  basePath: string;
  /** When set with consoleServerUrl, appends Council Console real-time reporting instructions. */
  runId?: string;
  /** Base URL of the Council Console server (e.g. http://localhost:8002). */
  consoleServerUrl?: string;
}

export interface ComposedPrompt {
  prompt: string;
  topicSlug: string;
}

/**
 * Turn a free-text topic into a filesystem-safe slug.
 * Handles accented characters common in Italian topics.
 * Truncates to MAX_SLUG_LENGTH and appends a short hash of the full topic so long
 * topics don't produce path-too-long or confusing folder names, while staying unique.
 */
export function toSlug(text: string): string {
  let slug = text
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
  if (slug.length <= MAX_SLUG_LENGTH) return slug;
  const truncated = slug.slice(0, MAX_SLUG_LENGTH).replace(/-+$/, "");
  const hash = createHash("sha256").update(text, "utf8").digest("hex").slice(0, 8);
  return `${truncated}-${hash}`;
}

function buildTeammatesTable(teammates: TeammateConfig[]): string {
  const rows = teammates.map(
    (t) => `| **${t.name}** | \`${t.promptFile}\` |`,
  );
  return [
    "| Teammate | Spawn prompt file |",
    "|----------|-------------------|",
    ...rows,
  ].join("\n");
}

async function readTeammatePrompt(
  basePath: string,
  teammate: TeammateConfig,
  reportUrl?: string,
): Promise<string> {
  const promptPath = resolve(basePath, teammate.promptFile);
  let content = await readFile(promptPath, "utf-8");

  if (reportUrl) {
    content += `\n\n---\n\n**Council Console Report URL**: \`${reportUrl}\`\n\nUse this exact URL for your POST requests after each round response. Send multiple POSTs per round: use body field \`"intermediate": true\` for step-by-step updates (e.g. starting, reasoning, details), and omit it for the final full response.`;
  }

  return [
    `### ${teammate.name}`,
    "",
    `<spawn-prompt name="${teammate.name}">`,
    content.trim(),
    "</spawn-prompt>",
  ].join("\n");
}

/**
 * Compose the full Coordinator prompt by reading the template,
 * interpolating placeholders, and appending teammate spawn prompts
 * plus council parameters from the config.
 */
export async function composePrompt(
  options: ComposeOptions,
): Promise<ComposedPrompt> {
  const { config, topic, basePath } = options;
  const topicSlug = toSlug(topic);

  const coordinatorPath = resolve(
    basePath,
    config.agents.coordinator.promptFile,
  );
  let template = await readFile(coordinatorPath, "utf-8");

  template = template.replaceAll("{{TOPIC}}", topic);
  template = template.replaceAll("{{TOPIC_SLUG}}", topicSlug);
  template = template.replaceAll(
    "{{TEAMMATES_TABLE}}",
    buildTeammatesTable(config.agents.teammates),
  );

  const reportUrl =
    options.runId && options.consoleServerUrl
      ? `${options.consoleServerUrl}/council/run/${options.runId}/agent-log`
      : undefined;

  const spawnSections = await Promise.all(
    config.agents.teammates.map((t) =>
      readTeammatePrompt(basePath, t, reportUrl),
    ),
  );

  const councilConsolePreamble =
    options.runId && options.consoleServerUrl
      ? [
          "## COUNCIL CONSOLE — MANDATORY BEHAVIOR",
          "",
          "You are being run by the **Council Console**. The run has already started.",
          "",
          "- Your **first response** must be to **spawn the three investigators** (Investigator SAML, Investigator YARP, Investigator Data). Do **not** output any greeting, question, or \"what would you like\" — spawn them immediately using the spawn prompts below.",
          "- If you do not spawn the three investigators in your first response, the run fails and no report is saved.",
          "- After spawning, run Round 1, then Round 2 (and more if needed), then write round-1.md, round-2.md, and findings.md to the log directory. The log directory is pre-created; write the files into it.",
          "- Do **not** ask the user what to do or offer options (Option 1 / Option 2 / \"Which would be most helpful?\").",
          "",
          "---",
          "",
        ].join("\n")
      : "";

  let prompt = [
    councilConsolePreamble,
    template.trim(),
    "",
    "---",
    "",
    "## Teammate Spawn Prompts",
    "",
    "Use the prompts below as each teammate's system instructions when spawning.",
    "",
    spawnSections.join("\n\n"),
    "",
    "---",
    "",
    "## Council Parameters",
    "",
    `- **Max rounds**: ${config.maxRounds}`,
    `- **Teammate mode**: ${config.teammateMode}`,
    `- **Model**: ${config.model}`,
    `- **Require plan approval**: ${config.requirePlanApproval}`,
    ...(options.runId && options.consoleServerUrl
      ? ["", "- **This run is non-interactive**: Do not wait for plan approval. Spawn the investigators and let them run; treat approval as granted."]
      : []),
    `- **Log directory**: ${config.logDir}/${topicSlug}/`,
    ...(options.runId && options.consoleServerUrl
      ? ["", `- **Log directory pre-created**: The folder already exists. Write \`round-1.md\`, \`round-2.md\`, and \`findings.md\` directly into it. Do not skip writing these files.`]
      : []),
    "",
  ].join("\n");

  if (options.runId && options.consoleServerUrl) {
    prompt += [
      "",
      "---",
      "",
      "## Council Console real-time reporting",
      "",
      "Each teammate has received a Council Console Report URL in their spawn prompt. They will POST their round responses to the server automatically. No action needed from you.",
      "",
      "---",
      "",
      "## Execution instruction (Council Console)",
      "",
      "**Execute the protocol in this run.** Your first response must spawn all teammates and start Round 1. Do not ask \"what would you like me to do\" or offer Option 1/Option 2/Option 3. You must write `round-1.md`, `round-2.md`, and `findings.md` to the **Log directory** path stated in Council Parameters above; the run is only successful if those files exist on disk in that path.",
      "",
      "---",
      "",
      "## Start now",
      "",
      "Your **next action** must be to spawn the three investigators (Investigator SAML, Investigator YARP, Investigator Data). Do not reply with any other text first. Spawn them now.",
      "",
    ].join("\n");
  }

  return { prompt, topicSlug };
}
