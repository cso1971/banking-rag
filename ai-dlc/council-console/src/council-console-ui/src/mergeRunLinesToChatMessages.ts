import type { LogLine, LogMessage } from "./api";

/** Formato orario coerente con i log (HH:mm:ss) quando possibile. */
export function formatLineTimestamp(ts: string): string {
  const d = new Date(ts);
  if (!Number.isNaN(d.getTime())) {
    return d.toLocaleTimeString(undefined, {
      hour: "2-digit",
      minute: "2-digit",
      second: "2-digit",
      hour12: false,
    });
  }
  return ts;
}

/**
 * Unisce le righe raggruppate per speaker in un'unica lista ordinata per timestamp,
 * con tie-break stabile (speaker + indice nella lista dello speaker).
 */
export function mergeLinesBySpeakerToLogMessages(
  linesBySpeaker: Record<string, LogLine[]>
): LogMessage[] {
  type Entry = { line: LogLine; sortKey: number; tie: string };

  const entries: Entry[] = [];
  const speakers = Object.keys(linesBySpeaker).sort();

  for (const speaker of speakers) {
    const lines = linesBySpeaker[speaker] ?? [];
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i];
      const t = Date.parse(line.ts);
      const sortKey = Number.isNaN(t) ? 0 : t;
      entries.push({
        line,
        sortKey,
        tie: `${speaker}\0${i.toString().padStart(8, "0")}`,
      });
    }
  }

  entries.sort((a, b) => {
    if (a.sortKey !== b.sortKey) return a.sortKey - b.sortKey;
    return a.tie.localeCompare(b.tie);
  });

  return entries.map(({ line }) => ({
    timestamp: formatLineTimestamp(line.ts),
    agent: line.speaker,
    content: line.text,
    lineType: line.intermediate ? "intermediate" : "line",
    intermediate: line.intermediate,
  }));
}
