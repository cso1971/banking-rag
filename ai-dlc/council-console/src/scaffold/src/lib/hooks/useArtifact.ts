import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import type { Artifact, ArtifactSummary } from "@/lib/api";

export function useArtifacts() {
  const [data, setData] = useState<ArtifactSummary[] | null>(null);
  useEffect(() => { let live = true; api.listArtifacts().then(d => live && setData(d)); return () => { live = false; }; }, []);
  return data;
}

export function useArtifact(id: string | null) {
  const [data, setData] = useState<Artifact | null>(null);
  useEffect(() => {
    if (!id) return;
    let live = true;
    api.getArtifact(id).then(d => live && setData(d));
    return () => { live = false; };
  }, [id]);
  return data;
}
