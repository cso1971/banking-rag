export type AgentName =
  | "Coordinator"
  | "Product Analyst"
  | "Architect"
  | "QA Strategist";

export type LineType =
  | "message"
  | "tool_call"
  | "step"
  | "result"
  | "council";

export interface LogMessage {
  timestamp: string;
  agent: string;
  content: string;
  rawLine: string;
  lineType: LineType;
}

const TIMESTAMP_RE = /^(\d{2}:\d{2}:\d{2})/;

const AGENT_PATTERNS: [RegExp, AgentName][] = [
  [/- \*\*Product Analyst\*\*\s*—/, "Product Analyst"],
  [/- \*\*Architect\*\*\s*—/, "Architect"],
  [/- \*\*QA Strategist\*\*\s*—/, "QA Strategist"],
  [/\[council\]/, "Coordinator"],
];

const PREFIX_RE =
  /^(?:\[step\])?(?:\[council\]\s?|\[tool_call\]\s?|\[step\]\s?|\[result\]\s?)/;

const LINE_TYPE_ORDER: [RegExp, LineType][] = [
  [/^\[tool_call\]/, "tool_call"],
  [/^\[result\]/, "result"],
  [/^\[step\]\[council\]/, "council"],
  [/^\[step\]/, "step"],
  [/^\[council\]/, "council"],
];

const FILE_TO_AGENT: Record<string, AgentName> = {
  coordinator: "Coordinator",
  produce: "Product Analyst",
  architect: "Architect",
  qa: "QA Strategist",
};

/**
 * Derive an agent name from a log filename.
 * E.g. "produce.log" → "Product Analyst", "architect.log" → "Architect".
 */
export function agentFromFileName(fileName: string): string {
  const base = fileName.replace(/\.log$/i, "").toLowerCase();
  return FILE_TO_AGENT[base] ?? base;
}

/**
 * Identify the agent from a line's content using known patterns.
 * Falls back to `fallbackAgent` when no pattern matches.
 */
export function identifyAgent(
  line: string,
  fallbackAgent: string,
): string {
  for (const [pattern, agent] of AGENT_PATTERNS) {
    if (pattern.test(line)) return agent;
  }
  return fallbackAgent;
}

function detectLineType(firstLine: string): LineType {
  for (const [pattern, type] of LINE_TYPE_ORDER) {
    if (pattern.test(firstLine)) return type;
  }
  return "message";
}

function stripPrefix(text: string): string {
  return text.replace(PREFIX_RE, "").trimStart();
}

/**
 * Parse raw log file content into structured messages.
 *
 * Lines starting with `HH:MM:SS` begin a new message; subsequent lines
 * without a timestamp prefix are treated as continuation lines and are
 * appended to the previous message.
 */
export function parseLogContent(
  content: string,
  fallbackAgent: string,
): LogMessage[] {
  const lines = content.split("\n");
  const messages: LogMessage[] = [];

  let curTimestamp: string | null = null;
  let curBodyLines: string[] = [];
  let curRawLines: string[] = [];

  function flush(): void {
    if (!curTimestamp || curBodyLines.length === 0) return;

    const raw = curRawLines.join("\n");
    const firstLine = curBodyLines[0];
    const lineType = detectLineType(firstLine);

    const cleanedFirst = stripPrefix(firstLine);
    const bodyParts =
      curBodyLines.length > 1
        ? [cleanedFirst, ...curBodyLines.slice(1)]
        : [cleanedFirst];
    const messageContent = bodyParts.join("\n");

    if (!messageContent.trim()) return;

    messages.push({
      timestamp: curTimestamp,
      agent: identifyAgent(raw, fallbackAgent),
      content: messageContent,
      rawLine: raw,
      lineType,
    });
  }

  for (const line of lines) {
    const tsMatch = TIMESTAMP_RE.exec(line);
    if (tsMatch) {
      flush();
      curTimestamp = tsMatch[1];
      curBodyLines = [line.slice(tsMatch[0].length)];
      curRawLines = [line];
    } else if (line.trim()) {
      curBodyLines.push(line);
      curRawLines.push(line);
    } else if (curBodyLines.length > 0) {
      curBodyLines.push("");
      curRawLines.push("");
    }
  }
  flush();

  return messages;
}

/**
 * Merge multiple sets of log messages into a single sorted stream.
 *
 * Messages are sorted by `timestamp` (HH:MM:SS string comparison).
 * When `deduplicate` is true, messages with the same timestamp and
 * identical first 120 chars of content are collapsed (keeps the first
 * occurrence).
 */
export function mergeLogMessages(
  messageSets: LogMessage[][],
  deduplicate = true,
): LogMessage[] {
  const all = messageSets.flat();
  all.sort((a, b) => a.timestamp.localeCompare(b.timestamp));

  if (!deduplicate) return all;

  const seen = new Set<string>();
  return all.filter((msg) => {
    const key = `${msg.timestamp}|${msg.content.slice(0, 120)}`;
    if (seen.has(key)) return false;
    seen.add(key);
    return true;
  });
}
