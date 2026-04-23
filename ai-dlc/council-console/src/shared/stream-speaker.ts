/**
 * Speaker attribution for Claude assistant stream events.
 * Produces { speaker, text } for each line; uses heuristics on content
 * (## TeammateName, ### TeammateName, Round N markers) when the event
 * does not expose an agent/source field.
 */

export interface ClaudeStreamEvent {
  type: string;
  [key: string]: unknown;
}

export interface SpeakerLine {
  speaker: string;
  text: string;
}

const COORDINATOR_DEFAULT = "Coordinator";

function escapeRegExp(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

/** Marker patterns: ## Product Analyst — Round 1, ### Architect, etc. */
function detectSpeakerFromLine(
  line: string,
  teammateNames: string[],
): string | null {
  const trimmed = line.trim();
  for (const name of teammateNames) {
    if (trimmed.startsWith(`## ${name}`) || trimmed.startsWith(`### ${name}`)) {
      return name;
    }
    if (trimmed === name || trimmed.startsWith(`${name} —`) || trimmed.startsWith(`${name}:`)) {
      return name;
    }
    const nameRe = escapeRegExp(name);
    // Markdown bold labels: **Investigator SAML**: ...
    if (new RegExp(`^(?:[-*]\\s+)?\\*\\*${nameRe}\\*\\*\\s*[:—-]`).test(trimmed)) {
      return name;
    }
    // Plain bullet labels: - Investigator SAML: ...
    if (new RegExp(`^(?:[-*]\\s+)+${nameRe}\\s*[:—-]`).test(trimmed)) {
      return name;
    }
    // Arrow labels: Investigator SAML -> Investigator YARP
    if (new RegExp(`^(?:[-*]\\s+)?${nameRe}\\s*[-=]?>`).test(trimmed)) {
      return name;
    }
    // Spawn prompt tags: <spawn-prompt name="Investigator SAML">
    if (new RegExp(`^<spawn-prompt\\s+name=["']${nameRe}["']>`).test(trimmed)) {
      return name;
    }
  }
  return null;
}

function extractTextBlocks(message: unknown): Array<{ type: string; text?: string; name?: string; input?: unknown }> {
  if (typeof message === "string") {
    return [{ type: "text", text: message }];
  }
  const obj = message as { content?: Array<Record<string, unknown>> } | undefined;
  const content = obj?.content ?? [];
  return content.map((block) => ({
    type: (block.type as string) ?? "text",
    text: block.text as string | undefined,
    name: block.name as string | undefined,
    input: block.input,
  }));
}

export interface StreamSpeakerOptions {
  teammateNames: string[];
  coordinatorName?: string;
}

/**
 * Creates a stateful processor that attributes each line of assistant output
 * to a speaker (Coordinator or a teammate) using event metadata when available,
 * or heuristics on content (## TeammateName, ### TeammateName, etc.).
 */
export function createStreamSpeaker(options: StreamSpeakerOptions): {
  processEvent: (event: ClaudeStreamEvent) => SpeakerLine[];
} {
  const { teammateNames, coordinatorName = COORDINATOR_DEFAULT } = options;
  let currentSpeaker = coordinatorName;

  function processEvent(event: ClaudeStreamEvent): SpeakerLine[] {
    if (event.type !== "assistant") {
      return [];
    }

    const eventSpeaker = (event.agent ?? event.source ?? event.role) as string | undefined;
    if (eventSpeaker && typeof eventSpeaker === "string") {
      currentSpeaker = eventSpeaker;
    }

    const message = event.message;
    const blocks = extractTextBlocks(message);
    const out: SpeakerLine[] = [];

    for (const block of blocks) {
      if (block.type === "text" && block.text !== undefined) {
        const text = block.text.trim();
        if (!text) continue;

        const lines = text.split(/\r?\n/);
        for (const line of lines) {
          const detected = detectSpeakerFromLine(line, teammateNames);
          if (detected) {
            currentSpeaker = detected;
          }
          out.push({ speaker: currentSpeaker, text: line });
        }
      } else if (block.type === "tool_use") {
        const toolName = block.name ?? "unknown";
        const inputStr =
          typeof block.input === "object" && block.input !== null
            ? JSON.stringify(block.input)
            : String(block.input ?? "");
        const truncated =
          inputStr.length > 200 ? inputStr.slice(0, 200) + "…" : inputStr;
        out.push({
          speaker: currentSpeaker,
          text: `[tool_call] ${toolName}(${truncated})`,
        });
      }
    }

    return out;
  }

  return { processEvent };
}
