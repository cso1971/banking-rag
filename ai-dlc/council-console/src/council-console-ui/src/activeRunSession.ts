/**
 * Persiste la run del consiglio attiva nella sessione del browser così che
 * navigando tra Console e Team Mates Chat (o ricaricando la pagina) lo stato
 * non si perda quando i componenti React si smontano.
 */
const STORAGE_KEY = "councilConsoleActiveRun";

export interface ActiveRunPayload {
  runId: string;
  topicDisplay: string;
  speakers?: string[];
}

export function saveActiveRun(payload: ActiveRunPayload): void {
  try {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(payload));
  } catch {
    /* ignore quota / private mode */
  }
}

export function loadActiveRun(): ActiveRunPayload | null {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as ActiveRunPayload;
    if (!parsed?.runId || typeof parsed.runId !== "string") return null;
    return parsed;
  } catch {
    return null;
  }
}

export function clearActiveRun(): void {
  try {
    sessionStorage.removeItem(STORAGE_KEY);
  } catch {
    /* ignore */
  }
}
