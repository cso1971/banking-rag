# RAG vs Generalist Dispatch — Focal Context

Use this as a quick anchor; full protocol lives in `CLAUDE.md`.

## What this council is for

This council **produces comparison artefacts** under `Docs/where-rag-wins/<slug>/` that demonstrate, prompt by prompt, where the EPD Knowledge RAG outperforms (or matches) a generalist Claude Opus 4.6 baseline on CH-EPR regulatory questions.

For each prompt not yet compared, the council writes three files:

- `<slug>-rag.md` — raw RAG EPD response (MCP-driven)
- `<slug>-generalist.md` — raw Claude Opus 4.6 response without retrieval tooling
- `<slug>-summary.md` — blind qualitative comparison with 1–10 scores

It also updates the scorecard in `Docs/where-rag-wins/prompt-for-comparison.md`.

## Input

- `Docs/where-rag-wins/prompt-for-comparison.md` — source of prompts, organised in sections `### X.Y`. Each prompt has a `> **Prompt:** …` blockquote, a `**Hallucination risk:** …` line, and a `**Verification source:** …` line.

## Output

- `Docs/where-rag-wins/<slug>/` — one folder per newly-compared prompt, with the three files above.
- `Docs/where-rag-wins/prompt-for-comparison.md` — scorecard table updated with one new row per comparison; column header renamed `GPT` → `Generalist` on the first run.

## Pattern

Dispatch (fan-out / fan-in), not deliberative. No voting. Workers produce files; the Orchestrator coordinates.

## Paths and `additionalDirs`

`additionalDirs: ["../../../../"]` → RAG-EPD repository root, so all agents can read `Docs/where-rag-wins/`, `src/`, `corpus/`, etc.
