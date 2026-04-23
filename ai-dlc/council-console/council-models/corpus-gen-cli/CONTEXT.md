# Corpus Generation CLI — focal context

Use this as a quick anchor; full protocol and stack detail live in `CLAUDE.md` and `.claude/skills/`.

## What this council is for

Deliberations target the conversion of `scripts/generate-corpus.ps1` (an 830-line PowerShell script) into a **dedicated .NET 9 console application** (`EpdKnowledge.CorpusGen` or similar) that can be built, tested, and run from the command line as part of the existing RAG-EPD solution.

The script currently:

1. Defines a **manifest of 22 IHE transactions** with metadata (Id, Name, URLs, output file, layer, cross-boundary flag, few-shot reference)
2. **Scrapes HTML** from CH-EPR FHIR IG and IHE base specification pages
3. **Converts HTML to clean text** (strip boilerplate, headings to markdown, entities, whitespace)
4. **Calls the Anthropic Claude API** to generate enriched RAG corpus markdown using a system prompt + scraped content + few-shot example
5. **Validates output** (H1 count, H2 count >= 4, Transaction/Layer/ContentType annotations)
6. **Writes** UTF-8-no-BOM markdown files to `corpus/standards/`

Primary references: `scripts/generate-corpus.ps1`, `Docs/corpus-generation-pipeline.md`, `AGENTS.md`.

## Layout (RAG-EPD repo root)

| Area | Path | Role |
|------|------|------|
| Current script | `scripts/generate-corpus.ps1` | Source of truth for behavior to replicate |
| Pipeline docs | `Docs/corpus-generation-pipeline.md` | Source tiers, HITL, templates, multi-lang rules |
| Existing solution | `src/` | .NET solution projects — new CLI joins here |
| Corpus output | `corpus/standards/` | Target directory for generated markdown |
| Agent guide | `AGENTS.md` | Chunking, embedding, Qdrant, MCP conventions |

## Paths and `additionalDirs`

Use the **RAG-EPD** repository root for mental models when reading code and docs. This model's `council.config.json` adds `../../../../` so agents can read `scripts/`, `Docs/`, `src/`, `corpus/`, and the rest of the project. Typical **Config path** in the UI: `council-models/corpus-gen-cli/council.config.json` (relative to `council-console/`).

## User roles (domain actors)

- **Knowledge Curator** — primary user: runs the corpus generator, reviews output, manages the manifest
- **EPD Developer** — consumer of the generated corpus via RAG search; benefits from consistent, high-quality chunks
- **Platform Engineer** — may schedule corpus generation as a CI/CD step or CronJob
- **Team Lead / Reviewer** — HITL reviewer for generated content; approves corpus additions
