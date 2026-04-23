# Corpus Generation Dispatch — Focal Context

Use this as a quick anchor; full protocol and category rules live in `CLAUDE.md`.

## What this council is for

This council uses a **dispatch (fan-out / fan-in)** pattern to **produce corpus artefacts** — categorised Markdown files ready for the RAG-EPD ingestion pipeline. Unlike the deliberative council in `corpus-gen-cli/` (which converges on decisions), this council spawns independent domain workers that each write files to their own corpus subdirectory.

The corpus feeds into `MarkdownChunker` → ONNX embedding → Qdrant, powering the MCP search tools at query time.

## Corpus categories and output paths

| Category | Output directory | Layer | Worker |
|----------|-----------------|-------|--------|
| IHE transactions | `corpus/IHE/` | Standard | IHE Worker |
| FHIR profiles | `corpus/FHIR/` | Standard | FHIR Worker |
| Legal texts | `corpus/legal/` | Law | Legal Worker |
| Internal docs | `corpus/internal/` | Shared | Internal Worker |
| Configuration | `corpus/config/` | Shared | Config Worker |

## SourceTier content model (6 tiers)

Every H2 chunk carries a mandatory `SourceTier` footer. Tiers form a precedence hierarchy (lower = more authoritative):

`IheBase` → `ChEpd` → `Authoritative` → `ImplShared` → `ImplCsharp` → `ImplKotlin`

IHE files use all 6 tiers. FHIR uses 1–3. Legal uses `ChEpd`. Config/Internal use `ImplShared`. See `CLAUDE.md` for full rules.

## Key input

- `manifest.json` — Extended manifest with per-category entries, source URLs, tiers, and output file names.
- `Docs/corpus-generation-pipeline.md` — Source tier precedence, HITL checkpoints, SOAP/XDS templates.
- `Docs/corpus-5tier-analysis.md` — 6-tier analysis: rationale, H2 ordering, tier-to-category mapping.
- `AGENTS.md` — Chunking rules, embedding conventions, Qdrant schema, MCP tool contracts.

## Paths and `additionalDirs`

The `council.config.json` adds `../../../../` so all agents can read `scripts/`, `Docs/`, `src/`, `corpus/`, and the rest of the RAG-EPD repository root.
