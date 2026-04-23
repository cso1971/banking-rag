import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import type { RunSummary } from "@/lib/api";

export function useRuns(params?: { outcome?: RunSummary["outcome"]; q?: string }) {
  const [data, setData] = useState<RunSummary[] | null>(null);
  const [error, setError] = useState<unknown>(null);
  useEffect(() => {
    let live = true;
    api.listRuns(params).then(d => live && setData(d)).catch(e => live && setError(e));
    return () => { live = false; };
  }, [params?.outcome, params?.q]);
  return { data, error, loading: !data && !error };
}

export function useActiveRuns() {
  const [data, setData] = useState<RunSummary[] | null>(null);
  useEffect(() => { let live = true; api.listActiveRuns().then(d => live && setData(d)); return () => { live = false; }; }, []);
  return data;
}
