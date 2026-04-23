import { useEffect, useRef, useState } from "react";
import { councilStreamWsUrl, type LogLine, type RunStatus } from "./api";

export const DEFAULT_SPEAKERS = [
  "Coordinator",
  "Product Analyst",
  "Architect",
  "QA Strategist",
];

export interface RunStreamState {
  linesBySpeaker: Record<string, LogLine[]>;
  done: boolean;
  status: RunStatus | null;
}

export function useRunStream(runId: string | null): RunStreamState {
  const [state, setState] = useState<RunStreamState>({
    linesBySpeaker: {},
    done: false,
    status: null,
  });
  const wsRef = useRef<WebSocket | null>(null);

  useEffect(() => {
    if (!runId) {
      return;
    }

    setState({
      linesBySpeaker: {},
      done: false,
      status: null,
    });

    const ws = new WebSocket(councilStreamWsUrl(runId));
    wsRef.current = ws;

    ws.onmessage = (ev) => {
      const msg = JSON.parse(ev.data) as
        | { type: "line"; ts: string; speaker: string; text: string; intermediate?: boolean }
        | { type: "done"; status: RunStatus; finishedAt?: string | null }
        | { type: "error"; message: string };
      if (msg.type === "line") {
        setState((prev) => {
          const speaker = msg.speaker ?? "Coordinator";
          const next = { ...prev.linesBySpeaker };
          if (!next[speaker]) next[speaker] = [];
          next[speaker] = [
            ...next[speaker],
            {
              ts: msg.ts,
              speaker,
              text: msg.text,
              ...(msg.intermediate !== undefined && {
                intermediate: msg.intermediate,
              }),
            },
          ];
          return { ...prev, linesBySpeaker: next };
        });
      } else if (msg.type === "done") {
        setState((prev) => ({
          ...prev,
          done: true,
          status: msg.status ?? null,
        }));
      }
    };

    ws.onerror = () => {
      setState((prev) => ({
        ...prev,
        done: true,
        status: "error",
      }));
    };

    return () => {
      ws.close();
      wsRef.current = null;
    };
  }, [runId]);

  return state;
}
