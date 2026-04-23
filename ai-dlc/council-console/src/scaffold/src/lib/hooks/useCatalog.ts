import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import type { Agent, Model } from "@/lib/api";

let agentsCache: Agent[] | null = null;
let modelsCache: Model[] | null = null;

export function useAgents() {
  const [data, setData] = useState<Agent[] | null>(agentsCache);
  useEffect(() => {
    if (agentsCache) return;
    let live = true;
    api.listAgents().then(d => { if (!live) return; agentsCache = d; setData(d); });
    return () => { live = false; };
  }, []);
  return data;
}

export function useAgent(id: string | null) {
  const agents = useAgents();
  return agents?.find(a => a.id === id) ?? null;
}

export function useAgentMap() {
  const agents = useAgents();
  if (!agents) return null;
  const map: Record<string, Agent> = {};
  for (const a of agents) map[a.id] = a;
  return map;
}

export function useModels() {
  const [data, setData] = useState<Model[] | null>(modelsCache);
  useEffect(() => {
    if (modelsCache) return;
    let live = true;
    api.listModels().then(d => { if (!live) return; modelsCache = d; setData(d); });
    return () => { live = false; };
  }, []);
  return data;
}
