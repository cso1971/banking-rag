# Deliberative council — EPD Knowledge RAG scope

Hub-and-spoke council (Coordinator + Product Analyst + Architect + QA Strategist + Devil's Advocate) with **domain context, agents, and skills** aimed at the **RAG-EPD** repository: the .NET 9 EPD Knowledge RAG system (Qdrant, ONNX embedding/reranker, MCP SSE, ingestion), corpus under `Docs/`, `src/`, `corpus/`, etc.

Same protocol as [`hub-and-spoke-console`](../hub-and-spoke-console/) (`CLAUDE.md` voting, `council-log/` outcomes). This variant frames **EPD Knowledge RAG** as the product under the **RAG-EPD** workspace root.

## Layout

| Path | Purpose |
|------|---------|
| `CLAUDE.md` | Shared protocol + RAG-EPD project context |
| `CONTEXT.md` | Short focal anchor (`@CONTEXT.md` from `CLAUDE.md`) |
| `council.config.json` | Team, `logDir`, `additionalDirs` → **RAG-EPD** repo root |
| `agents/*.md` | Coordinator + teammates |
| `.claude/skills/` | `rag-epd-architecture`, `epd-domain-knowledge`, `story-writing-rag`, `rag-testing-strategy` |
| `council-log/` | Run output (see `.gitkeep`) |

## Run

Use whatever launcher you run against **Council Console**; point it at this config with a path **relative to the `council-console/` root**, for example:

```text
council-models/hub-and-spoke-rag/council.config.json
```

**Council Console UI**: set **Config path** to that value when the server’s project root is `council-console/`.

## `additionalDirs`

Paths are relative to this folder (the directory containing `council.config.json`):

- `../../../../` — **RAG-EPD** repository root (`Docs/`, `src/`, `corpus/`, `ai-dlc/`, etc.)
