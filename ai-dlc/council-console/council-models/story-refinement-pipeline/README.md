# Story Refinement Pipeline (RAG-EPD)

Two-stage pipeline: **deliberation output** → **refined stories** → **atomic Claude Code task prompts**, scoped for the **RAG-EPD** / **EPD Knowledge RAG** project (.NET 9, Qdrant, ONNX, MCP SSE, ingestion).

`additionalDirs` in both stages points to the **RAG-EPD repository root** (`../../../../../` from each stage folder) so agents read `src/`, `Docs/`, `corpus/`, etc.

## Stages

| Stage | Config path | Input | Output |
|-------|-------------|-------|--------|
| **1 — Story Refinery** | `stage-1-refinery/council.config.json` | `council-log/{slug}/` from a deliberative council (e.g. **hub-and-spoke-rag**) | `stories-refined/*.md` + `decision.md` |
| **2 — Task Decomposer** | `stage-2-decomposer/council.config.json` | Stage 1 output folder | `tasks/**/task-*.md` + `execution-order.md` |

## Example topics

**Stage 1** — deliberation under hub-and-spoke-rag:

```text
council-models/hub-and-spoke-rag/council-log/{topic-slug}
```

**Stage 2** — Stage 1 council-log slug:

```text
council-models/story-refinement-pipeline/stage-1-refinery/council-log/{slug-from-stage-1}
```

## Console UI

Set **Config path** relative to `council-console/`:

- `council-models/story-refinement-pipeline/stage-1-refinery/council.config.json`
- `council-models/story-refinement-pipeline/stage-2-decomposer/council.config.json`

## Final artifact shape (Stage 2)

```text
stage-2-decomposer/council-log/{slug}/
  decision.md
  tasks/
    01-{story-slug}/
      task-01-....md
      ...
    execution-order.md
```

Run tasks with:

```bash
claude --prompt-file tasks/01-.../task-01-....md
```

## vs deliberative councils

| | Hub-and-spoke-rag | This pipeline |
|--|-------------------|---------------|
| **Goal** | Consensus on scope | Implementation-ready prompts for RAG-EPD |
| **Protocol** | Votes | COMPLETE / GAPS_FOUND / ENRICHED (Stage 1); COMPLETE / ISSUES_FOUND (Stage 2) |
| **Max rounds** | 4 (debate) | 2 per stage |
