# Deliberative council — Corpus Generation CLI (.NET)

Hub-and-spoke council (Coordinator + Product Analyst + Architect + QA Strategist + Devil's Advocate) with **domain context, agents, and skills** aimed at converting the **PowerShell corpus-generation pipeline** (`scripts/generate-corpus.ps1`) into a dedicated **.NET 9 CLI application** within the **RAG-EPD** repository.

Same protocol as [`hub-and-spoke-rag`](../hub-and-spoke-rag/) (`CLAUDE.md` voting, `council-log/` outcomes). This variant frames the **script-to-.NET conversion** as the product decision under deliberation.

## Layout

| Path | Purpose |
|------|---------|
| `CLAUDE.md` | Shared protocol + corpus-gen-cli project context |
| `CONTEXT.md` | Short focal anchor (`@CONTEXT.md` from `CLAUDE.md`) |
| `council.config.json` | Team, `logDir`, `additionalDirs` → **RAG-EPD** repo root |
| `agents/*.md` | Coordinator + teammates |
| `.claude/skills/` | `dotnet-cli-architecture`, `corpus-generation-domain`, `story-writing-cli`, `cli-testing-strategy` |
| `council-log/` | Run output (see `.gitkeep`) |

## Run

Use whatever launcher you run against **Council Console**; point it at this config with a path **relative to the `council-console/` root**, for example:

```text
council-models/corpus-gen-cli/council.config.json
```

**Council Console UI**: set **Config path** to that value when the server's project root is `council-console/`.

## `additionalDirs`

Paths are relative to this folder (the directory containing `council.config.json`):

- `../../../../` — **RAG-EPD** repository root (`Docs/`, `src/`, `scripts/`, `corpus/`, `ai-dlc/`, etc.)
