import { useEffect, useRef, useState } from "react";
import { api } from "@/lib/api";
import type { LiveEvent, Run } from "@/lib/api";

export interface LiveRunState {
  run: Run | null;
  events: LiveEvent[];
  connected: boolean;
  error: unknown;
}

/** Subscribes to SSE for a run id. Buffers events; exposes current Run snapshot. */
export function useLiveRun(runId: string | null): LiveRunState {
  const [run, setRun] = useState<Run | null>(null);
  const [events, setEvents] = useState<LiveEvent[]>([]);
  const [connected, setConnected] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const unsubRef = useRef<(() => void) | null>(null);

  useEffect(() => {
    if (!runId) return;
    let live = true;
    api.getRun(runId).then(r => live && setRun(r)).catch(e => live && setError(e));
    setConnected(true);
    unsubRef.current = api.subscribeToRun(
      runId,
      (e) => live && setEvents(prev => [...prev, e]),
      (err) => live && setError(err)
    );
    return () => {
      live = false;
      setConnected(false);
      unsubRef.current?.();
    };
  }, [runId]);

  return { run, events, connected, error };
}
