# Council of Agents — Shared Context

> This file is loaded by ALL agents (Orchestrator + teammates).
> It defines the project context, dispatch protocol, and rules that every participant must follow.

@CONTEXT.md

---

## Project Context

**EPD Knowledge RAG** is the RAG system in the **RAG-EPD** repository: a .NET 9 stack that indexes curated documentation and reference material into **Qdrant**, serves semantic search and reranking via **ONNX Runtime** (multilingual-e5-base embeddings + cross-encoder reranker), and exposes MCP tools over **StreamableHTTP** at `POST /mcp`. Treat the RAG-EPD workspace root (see `additionalDirs`) as the authoritative tree for `Docs/`, `src/`, `corpus/`, and deployment assets.

This council does **not** modify the RAG or the corpus. It **tests the RAG** by running prompts through it and comparing the output to an unassisted Claude Opus 4.6 baseline.

---

## Dispatch Protocol

### Participants

| Role | Type | Model | Responsibility |
|------|------|-------|----------------|
| **Orchestrator** | Coordinator | `sonnet` | Parses `prompt-for-comparison.md`, computes the missing-prompt queue, dispatches worker trios (per prompt), assembles, updates scorecard |
| **RAG Responder** | Teammate | `claude-opus-4-6` | Answers the prompt as a Cursor user would — with access to `mcp__epd-knowledge__*` MCP tools, free to choose how and how many times to query them |
| **Generalist Responder** | Teammate | `claude-opus-4-6` | Answers the prompt from model knowledge only — NO MCP tools, NO WebFetch, NO skills |
| **Judge** | Teammate | `claude-opus-4-6` | Reads the two responses BLIND and writes a scored comparison summary |

### Cycle overview

```
Round 1 — Generation:
  Orchestrator → auto-scan prompt-for-comparison.md → queue of missing slugs
  Orchestrator → operator approval of the queue
  For each slug in queue:
    parallel:
      RAG Responder        → Docs/where-rag-wins/<slug>/<slug>-rag.md
      Generalist Responder → Docs/where-rag-wins/<slug>/<slug>-generalist.md
    then:
      Judge → Docs/where-rag-wins/<slug>/<slug>-summary.md
  Orchestrator → appends scorecard rows, renames GPT → Generalist on first run

Round 2 — Rework (only if a worker FAILED in round 1):
  Orchestrator re-dispatches the failed worker(s) with the error
  If still failing → writes REVIEW-<slug>-<role>.md and reports to operator
```

### Worker report format

Every worker returns a structured report. Not votes — this is not deliberative.

```markdown
## {Worker Name} — Generation Report

**Status**: SUCCESS | FAILED

**Slug**: <slug>

**File written**: Docs/where-rag-wins/<slug>/<slug>-{rag|generalist|summary}.md

**Notes**:
- (for RAG Responder) MCP tools invoked and how many times each
- (for Generalist Responder) confirmation that no tools were used
- (for Judge) scores emitted and classification label

**Error (if FAILED)**:
- <trace or description>
```

---

## Hard rules (all agents)

1. **Do not modify** anything outside `Docs/where-rag-wins/` or `ai-dlc/council-console/council-models/rag-vs-generalist-dispatch/council-log/`.
2. **Do not regenerate** a comparison that already exists — if the folder `Docs/where-rag-wins/<slug>/` is present, skip the slug.
3. **Never rename or modify** existing `<slug>-gpt.md` files. They are historical ChatGPT responses.
4. **File encoding**: UTF-8, no BOM, LF line endings.
5. **RAG Responder MUST prefix** every prompt it processes with `"Interrogando il RAG EPD, "`. This is not optional.
6. **Generalist Responder MUST NOT** call any MCP tool, WebFetch, WebSearch, or external skill. If its tool config grants access, it must refuse to use them.
7. **Judge MUST NOT** read any file other than the two response files for its slug. Forbidden: consulting external URLs, reading the verification source from `prompt-for-comparison.md`, applying CH-EPR expertise as a grading input.

---

## Scorecard update rules (Orchestrator only)

On the **first run** (detected by the presence of the header `| # | Prompt topic | RAG | GPT | Gap | Classification | Folder |`):

1. Rename the header to `| # | Prompt topic | RAG | Generalist | Gap | Classification | Folder |`.
2. Adjust the separator line `|---|` accordingly.
3. Leave the six existing row values unchanged — ChatGPT scores are valid generalist scores.

On every run, for each newly-completed prompt:

1. Append a row to the Completed Comparisons table immediately after the last existing row.
2. Insert a mirrored sub-section `### X.Y <title> — [compared](<slug>/<slug>-summary.md)` with a one-paragraph result summary, placed inside the correct numeric section of `prompt-for-comparison.md`.

Gap mapping:

| `|rag - generalist|` | Label |
|---|---|
| 0–1 | Low |
| 2–3 | Medium |
| 4 | Medium-High |
| 5 | High |
| 6+ | Very High |

Classification mapping (copied from the Judge's overall classification line):

| Judge label | Scorecard cell |
|---|---|
| ✅ Correct | ✅ Correct |
| ⚠️ Partial | ⚠️ Partial |
| ❌ Hallucination | ❌ Hallucination |
| ⚠️❌ Partial + Hallucination | ⚠️❌ Partial + Hallucination |

---

## Slug derivation (Orchestrator)

From a heading `### X.Y <Title>`:

1. Take `<Title>`, lowercase.
2. Replace every sequence of non-`[a-z0-9]` characters with a single `-`.
3. Strip leading/trailing `-`.
4. Truncate at 60 characters (cut at the last `-` boundary).

Example: `3.1 Registry Stored Query Parameters (ITI-18)` → `registry-stored-query-parameters-iti-18`.

If a slug collision is detected (two titles produce the same slug), the Orchestrator aborts with an error and reports to the operator — manual edit to `prompt-for-comparison.md` is required.

---

## Auto-scan regex (Orchestrator)

Parse `Docs/where-rag-wins/prompt-for-comparison.md` with these rules:

- **Heading match**: `^### (\d+\.\d+) (.+?)(?: — \[compared\].*)?$` — captures `section_id` and `title`.
- **Prompt extraction**: within each section, collect the first blockquote block (consecutive lines starting with `>`). Strip the leading `> **Prompt:** ` from the first line and `> ` from continuation lines; join with spaces.
- **Skip rule**: skip sections whose heading matches `— \[compared\]` OR whose derived `Docs/where-rag-wins/<slug>/` folder already exists.
- **Output**: a list of `{section_id, title, slug, prompt_text}`.

---

## Council log format

All run output goes under `council-log/<YYYYMMDD-HHMMSS>/`:

| File | When | Content |
|---|---|---|
| `auto-scan.md` | Step 1 | Work queue: for each missing slug, the section_id, title, slug, full prompt_text |
| `dispatch-<slug>.md` | Before each prompt dispatch | Payload sent to each worker |
| `report-<slug>-<role>.md` | After each worker completes | Worker's structured report |
| `summary.md` | End of run | Per-slug status + scorecard diff applied to `prompt-for-comparison.md` |
| `REVIEW-<slug>-<role>.md` | On unrecoverable failure | Error trace + operator instructions |

