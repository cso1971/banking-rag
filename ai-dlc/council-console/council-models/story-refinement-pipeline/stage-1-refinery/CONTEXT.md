# Story Refinery — Focal Context (RAG-EPD)

Use this as a quick anchor; full protocol lives in `CLAUDE.md` and `.claude/skills/`.

## What this council does

Takes **deliberation output** (rounds, decision, findings, draft stories) — typically from **`hub-and-spoke-rag`** or another council whose topic was EPD Knowledge RAG — and refines it into **self-contained stories** for implementation in the **RAG-EPD** repo.

This is **not** a deliberative council: no voting. Refinement only: read, analyze, enrich, validate.

## Layout

| Area | Path | Role |
|------|------|------|
| This model | `council-models/story-refinement-pipeline/stage-1-refinery/` | Story refinement agents + skills |
| Stage 2 | `council-models/story-refinement-pipeline/stage-2-decomposer/` | Task decomposition (after Stage 1) |
| **RAG-EPD workspace** | Via `additionalDirs` (`../../../../../` → repo root) | `src/`, `Docs/`, `corpus/`, deployment |
| Deliberation output | Topic string | `council-log` folder to refine |

## Pinned deliberation input (this model)

**Always** read hub-and-spoke deliberation artifacts from this folder (relative to `council-console/`):

```text
council-models/hub-and-spoke-rag/council-log/analizza-questo-piano-per-integrare-nel-corpus-le-risorse-fhir-c-repos-rag-epd-d-10d2c671
```

The Council Console **topic** string is only used to derive `{{TOPIC_SLUG}}` for **this stage’s output** under `council-models/story-refinement-pipeline/stage-1-refinery/council-log/`. Use a short operator label when starting the run (for example `FHIR corpus refinement`); do **not** treat the topic as the deliberation folder path.

The Story Analyst reads `decision.md`, `round-*.md`, `findings.md` (if present), and `stories/*.md` (if present) **only** under the pinned folder above.

## Hub-and-spoke-rag vs this stage

| Aspect | Hub-and-spoke-rag | This stage |
|--------|-------------------|------------|
| Goal | Agree what to build | Make stories implementation-ready for RAG-EPD |
| Code base | RAG-EPD via `additionalDirs` | Same — read **.NET** sources under repo root |
| Output | decision + drafts | `stories-refined/*.md` |
