import { readFile, access } from "node:fs/promises";
import { resolve } from "node:path";

export interface TeammateConfig {
  name: string;
  promptFile: string;
}

export interface CoordinatorConfig {
  promptFile: string;
}

export interface AgentsConfig {
  coordinator: CoordinatorConfig;
  teammates: TeammateConfig[];
}

export interface CouncilConfig {
  maxRounds: number;
  teammateMode: string;
  model: string;
  requirePlanApproval: boolean;
  agents: AgentsConfig;
  logDir: string;
  additionalDirs?: string[];
}

export class ConfigError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "ConfigError";
  }
}

function assertString(value: unknown, field: string): asserts value is string {
  if (typeof value !== "string" || value.length === 0) {
    throw new ConfigError(`"${field}" must be a non-empty string`);
  }
}

function assertNumber(value: unknown, field: string): asserts value is number {
  if (typeof value !== "number" || !Number.isFinite(value)) {
    throw new ConfigError(`"${field}" must be a finite number`);
  }
}

function assertBoolean(value: unknown, field: string): asserts value is boolean {
  if (typeof value !== "boolean") {
    throw new ConfigError(`"${field}" must be a boolean`);
  }
}

function validateConfig(raw: unknown): CouncilConfig {
  if (raw === null || typeof raw !== "object") {
    throw new ConfigError("Config must be a JSON object");
  }

  const obj = raw as Record<string, unknown>;

  assertNumber(obj.maxRounds, "maxRounds");
  if (obj.maxRounds < 1) {
    throw new ConfigError(`"maxRounds" must be >= 1, got ${obj.maxRounds}`);
  }

  assertString(obj.teammateMode, "teammateMode");
  assertString(obj.model, "model");
  assertBoolean(obj.requirePlanApproval, "requirePlanApproval");
  assertString(obj.logDir, "logDir");

  if (obj.agents === null || typeof obj.agents !== "object") {
    throw new ConfigError(`"agents" must be an object`);
  }

  const agents = obj.agents as Record<string, unknown>;

  if (agents.coordinator === null || typeof agents.coordinator !== "object") {
    throw new ConfigError(`"agents.coordinator" must be an object`);
  }

  const coordinator = agents.coordinator as Record<string, unknown>;
  assertString(coordinator.promptFile, "agents.coordinator.promptFile");

  if (!Array.isArray(agents.teammates)) {
    throw new ConfigError(`"agents.teammates" must be an array`);
  }

  if (agents.teammates.length === 0) {
    throw new ConfigError(`"agents.teammates" must contain at least one teammate`);
  }

  const teammates = agents.teammates.map((t: unknown, i: number) => {
    if (t === null || typeof t !== "object") {
      throw new ConfigError(`"agents.teammates[${i}]" must be an object`);
    }
    const tm = t as Record<string, unknown>;
    assertString(tm.name, `agents.teammates[${i}].name`);
    assertString(tm.promptFile, `agents.teammates[${i}].promptFile`);
    return { name: tm.name, promptFile: tm.promptFile };
  });

  let additionalDirs: string[] | undefined;
  if (obj.additionalDirs !== undefined) {
    if (!Array.isArray(obj.additionalDirs)) {
      throw new ConfigError(`"additionalDirs" must be an array of strings`);
    }
    additionalDirs = obj.additionalDirs.map((d: unknown, i: number) => {
      if (typeof d !== "string" || d.length === 0) {
        throw new ConfigError(
          `"additionalDirs[${i}]" must be a non-empty string`,
        );
      }
      return d;
    });
  }

  return {
    maxRounds: obj.maxRounds as number,
    teammateMode: obj.teammateMode as string,
    model: obj.model as string,
    requirePlanApproval: obj.requirePlanApproval as boolean,
    agents: {
      coordinator: { promptFile: coordinator.promptFile as string },
      teammates,
    },
    logDir: obj.logDir as string,
    additionalDirs,
  };
}

/**
 * Load and validate a council config file.
 * @param configPath — path to the JSON config (absolute, or relative to `cwd`).
 */
export async function loadConfig(configPath: string): Promise<CouncilConfig> {
  const resolved = resolve(configPath);

  try {
    await access(resolved);
  } catch {
    throw new ConfigError(`Config file not found: ${resolved}`);
  }

  const raw = await readFile(resolved, "utf-8");

  let parsed: unknown;
  try {
    parsed = JSON.parse(raw);
  } catch (e) {
    throw new ConfigError(
      `Invalid JSON in config file: ${e instanceof Error ? e.message : String(e)}`,
    );
  }

  return validateConfig(parsed);
}
