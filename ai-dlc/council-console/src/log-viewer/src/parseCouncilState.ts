import type { LogLine } from "./api";

export type VoteType =
  | "APPROVE"
  | "OBJECT"
  | "PROPOSE"
  | "ABSTAIN"
  | "REJECT";

export interface VoteEntry {
  agent: string;
  vote: VoteType;
}

export interface RoundInfo {
  round: number;
  votes: VoteEntry[];
}

export interface CouncilState {
  rounds: RoundInfo[];
  currentRound: number;
  maxRounds: number;
}

const VOTE_RE =
  /\*\*Vote\*\*:\s*(APPROVE|OBJECT|PROPOSE|ABSTAIN|REJECT)/i;

const AGENT_NAMES = [
  "Product Analyst",
  "Architect",
  "QA Strategist",
];

const ROUND_RE = /Round\s+(\d+)/i;
const OUTCOME_RE = /\[council\]\s*Outcome:\s*\w+\s*—\s*(\d+)\s*round/i;

/**
 * Scan log lines to extract round numbers, votes, and overall progress.
 * Heuristic: looks for "[assistant] ## Agent — Round N Response" markers
 * and "**Vote**: APPROVE/OBJECT/..." patterns in assistant lines.
 */
export function parseCouncilState(lines: LogLine[]): CouncilState {
  const roundsMap = new Map<number, RoundInfo>();
  let maxDetectedRound = 0;
  let currentAgent: string | null = null;
  let currentRoundNum = 0;

  for (const line of lines) {
    const text = line.text;

    const outcomeMatch = OUTCOME_RE.exec(text);
    if (outcomeMatch) {
      maxDetectedRound = Math.max(
        maxDetectedRound,
        parseInt(outcomeMatch[1], 10),
      );
    }

    if (!text.startsWith("[assistant]")) continue;
    const body = text.slice("[assistant]".length).trim();

    const roundMatch = ROUND_RE.exec(body);
    if (roundMatch) {
      currentRoundNum = parseInt(roundMatch[1], 10);
      maxDetectedRound = Math.max(maxDetectedRound, currentRoundNum);
    }

    for (const name of AGENT_NAMES) {
      if (body.includes(name)) {
        currentAgent = name;
        break;
      }
    }

    const voteMatch = VOTE_RE.exec(body);
    if (voteMatch && currentAgent && currentRoundNum > 0) {
      if (!roundsMap.has(currentRoundNum)) {
        roundsMap.set(currentRoundNum, {
          round: currentRoundNum,
          votes: [],
        });
      }
      const round = roundsMap.get(currentRoundNum)!;
      const alreadyVoted = round.votes.some(
        (v) => v.agent === currentAgent,
      );
      if (!alreadyVoted) {
        round.votes.push({
          agent: currentAgent,
          vote: voteMatch[1].toUpperCase() as VoteType,
        });
      }
    }
  }

  const rounds = [...roundsMap.values()].sort((a, b) => a.round - b.round);

  return {
    rounds,
    currentRound: maxDetectedRound || (rounds.length > 0 ? rounds[rounds.length - 1].round : 0),
    maxRounds: 4,
  };
}
