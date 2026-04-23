# Compliance RAG Deliberation — focal context

Use this as a quick anchor; full protocol, domain notes, and retrieval detail live in `CLAUDE.md` and `.claude/skills/`.

## What this council is for

Deliberations target the design of a **banking compliance RAG** whose first vertical slice is a **DORA × FINMA 2023/1 operational resilience assistant**. The council produces **analytical output only** — a `decision.md` shaped as a **design memo** — and never generates corpus files, code, backlog items, or deployment artefacts.

Primary constraints that every round must respect:

- **Vector DB**: Qdrant (local dev + production-grade deployment).
- **LLM / embedding stack**: multilingual models end-to-end (embedding + reranker).
- **Hybrid search**: dense + sparse with explicit fusion strategy.
- **Corpus**: generated *upfront*, markdown-only, sourced from internal procedures to be authored; regulatory texts (DORA, FINMA 2023/1) referenced via stable citations inside procedure chunks, not ingested verbatim unless the council explicitly decides so.
- **Compliance first**: traceability, cross-reference integrity, versioning/effective-date awareness, jurisdictional clarity (EU vs CH).
- **Multi-audience**: the same chunk must be useful to seven distinct banking profiles (see below).

## Target user profiles (seven)

| Profile | What they typically ask | Dominant lens |
|---------|-------------------------|---------------|
| **Product Owner** | "What does DORA require us to deliver for operational resilience?" | Direct |
| **Software Architect** | "Which architectural capabilities must exist to meet DORA Art. X and FINMA margin Y?" | Build |
| **Developer** | "How do I implement the resilience test for scenario Z in our codebase?" | Build |
| **QA Tester** | "What are the acceptance criteria / observable behaviours for the resilience control C?" | Build |
| **Compliance Officer** | "Which regulatory requirement does procedure P satisfy? Is the citation to the right version?" | Govern |
| **Risk Manager** | "What residual risk remains after control C? Which incidents must be reported and by when?" | Govern |
| **Other stakeholder / domain expert** | Plain-language business questions, audits, internal reviews | Direct |

The three bands (**Build**, **Govern**, **Direct**) are the unit of the **Lens Pass** stage of the protocol (see `CLAUDE.md`).

## Layout (banking-rag repo root)

| Area | Path | Role |
|------|------|------|
| Councils | `ai-dlc/council-console/council-models/` | Council launcher configs and bundled models |
| This model | `ai-dlc/council-console/council-models/compliance-rag-deliberation/` | Protocol, agents, skills for the compliance-RAG analytical council |
| Future corpus | `corpus/` (not yet present) | Procedure markdown files, once generated |
| Future source | `src/` (not yet present) | RAG service / ingestion pipeline, once implementation phase starts |

## Paths and `additionalDirs`

`additionalDirs: ["../../../../"]` points to the `banking-rag/` repository root. Today that root contains only `ai-dlc/`; it is intentionally future-proofed so agents can read `corpus/`, `src/`, `Docs/`, etc. once those folders exist without config changes.

Typical **Config path** in the Council Console UI (when the server's project root is `council-console/`):

```text
council-models/compliance-rag-deliberation/council.config.json
```

## Output discipline

- **Only** analytical artefacts: `council-log/{topic-slug}/round-{n}.md` and one of `decision.md` / `rejection.md` / `escalation.md`.
- `decision.md` is a **design memo**: trade-off-driven recommendations, not user stories, not a task list, not ADRs.
- No `manifest.json`, no `corpus/` files, no code scaffolding. If the deliberation surfaces such needs, they are logged as **follow-up topics** inside the memo, to be delegated to a future implementation-oriented council.
