import type { CouncilApi } from "./types";
import { mockApi } from "./mock";
import { httpApi } from "./client";

const mode = import.meta.env.VITE_API_MODE ?? "mock";

export const api: CouncilApi = mode === "http" ? httpApi : mockApi;
export type { CouncilApi };
export * from "./types";
