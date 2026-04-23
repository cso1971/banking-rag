# Task Decomposer — Focal Context (RAG-EPD)

Use this as a quick anchor; full protocol lives in `CLAUDE.md` and `.claude/skills/`.

## What this council does

Takes **refined stories** from Stage 1 and produces **atomic task prompts** for Claude Code (`claude --prompt-file`) targeting the **RAG-EPD** codebase (.NET, Qdrant, ONNX, MCP, ingestion).

## Layout

| Area | Path | Role |
|------|------|------|
| Stage 1 | `council-models/story-refinement-pipeline/stage-1-refinery/` | Runs before this stage |
| This model | `council-models/story-refinement-pipeline/stage-2-decomposer/` | Task decomposition |
| **RAG-EPD workspace** | Via `additionalDirs` (`../../../../../`) | Implementation tree |
| Refined stories | Pinned Stage 1 `council-log/{slug}/stories-refined/` | Primary input |

## Pinned Stage 1 output (this model)

**Always** read Stage 1 refinery output from this folder (relative to `council-console/`):

```text
council-models/story-refinement-pipeline/stage-1-refinery/council-log/fai-refinement-di-c-repos-rag-epd-ai-dlc-council-console-council-models-hub-and-f2a7d431
```

The Council Console **topic** string only defines `{{TOPIC_SLUG}}` for **this stage’s output** under `council-models/story-refinement-pipeline/stage-2-decomposer/council-log/`. Use a short operator label when starting the run; do **not** treat the topic as the Stage 1 folder path.

Read `stories-refined/*.md`, `decision.md`, and `round-*.md` **only** from the pinned folder above.

## Constraint

Each task file must stay **self-contained**, with **verification** via `dotnet build`, `dotnet test`, Docker, or scripted checks — aligned to RAG-EPD, not generic Council Console TS apps.
