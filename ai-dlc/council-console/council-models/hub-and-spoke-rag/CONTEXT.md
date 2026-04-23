# EPD Knowledge RAG — focal context

Use this as a quick anchor; full protocol and stack detail live in `CLAUDE.md` and `.claude/skills/`.

## What this council is for

Deliberations target the **EPD Knowledge RAG** system: .NET 9 services (`EpdKnowledge.Core`, `EpdKnowledge.Ingestion`, `EpdKnowledge.Service`), Qdrant vector store, ONNX Runtime (multilingual-e5-base + cross-encoder reranker), MCP server (SSE), Docker/AKS deployment, ingestion from the shared corpus, and MCP tools such as `SearchInternalKnowledge`, `GetTransactionContext`, and `VerifyBoundaryCompliance`.

Primary references: `Docs/EPD Knowledge RAG.md`, `Docs/PoC Plan - Local.md`.

## Layout (RAG-EPD repo root)


| Area                        | Path                      | Role                                        |
| --------------------------- | ------------------------- | ------------------------------------------- |
| Documentation               | `Docs/`                   | Architecture, PoC plan, domain specs        |
| Source                      | `src/`                    | .NET solution projects, MCP host, ingestion |
| Corpus (as defined in repo) | `corpus/`                 | Indexed knowledge (shared-area policy)      |
| AI / councils               | `ai-dlc/council-console/` | Council launcher and bundled models         |


## Paths and `additionalDirs`

Use the **RAG-EPD** repository root for mental models when reading code and docs. This model’s `council.config.json` adds `**../../../../`** so agents can read `Docs/`, `src/`, `corpus/`, and the rest of the project. Typical **Config path** in the UI: `council-models/hub-and-spoke-rag/council.config.json` (relative to `council-console/`).

## User roles (domain actors)

- **EPD Developer** — uses RAG via MCP tools in Claude Code / Copilot
- **Knowledge Curator** — maintains the corpus and indexing scope
- **Platform Engineer** — AKS, Qdrant PVC, CronJob, containers
- **Team Lead / Reviewer** — spec compliance and cross-boundary review using the tools

