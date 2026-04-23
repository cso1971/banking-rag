# Dispatch council — Corpus Generation (fan-out / fan-in)

Orchestrator + 5 domain workers that produce categorised Markdown files for the RAG-EPD ingestion pipeline. Unlike the deliberative council in [`corpus-gen-cli/`](../corpus-gen-cli/) (which converges on decisions through voting rounds), this council **produces artefacts** — each worker writes files to its own `corpus/` subdirectory.

Same infrastructure as other council models (Council Console launcher, `CLAUDE.md` shared context, `council-log/` outcomes).

## Layout

| Path | Purpose |
|------|---------|
| `CLAUDE.md` | Shared protocol + dispatch-specific context |
| `CONTEXT.md` | Short focal anchor |
| `council.config.json` | Team config: Orchestrator + 5 workers, `maxRounds: 2`, worktree isolation |
| `manifest.json` | Extended multi-category manifest (22 IHE + FHIR + legal + config + internal) |
| `agents/orchestrator.md` | Orchestrator prompt (plan, dispatch, validate, assemble) |
| `agents/worker-*.md` | Domain worker prompts with category-specific chunking rules |
| `.mcp.json` | MCP server config (Telegram ask for operator escalation) |
| `council-log/` | Run output (dispatch plans, worker reports, validation reports) |

## Run

Point your Council Console launcher at this config, relative to the `council-console/` root:

```text
council-models/corpus-gen-dispatch/council.config.json
```

**Council Console UI**: set **Config path** to that value when the server's project root is `council-console/`.

## `additionalDirs`

Paths are relative to this folder (the directory containing `council.config.json`):

- `../../../../` — RAG-EPD repository root (`Docs/`, `src/`, `scripts/`, `corpus/`, `ai-dlc/`, etc.)

## Worker isolation

The Council Console runner does not support `isolation: "worktree"` as a teammate config field. However, workers are inherently isolated because each writes to a **distinct subdirectory** (`corpus/IHE/`, `corpus/FHIR/`, `corpus/legal/`, `corpus/internal/`, `corpus/config/`) — there is no file-level contention between workers even when running in-process.

## Dry-run workflow

1. Launch the council with a limited manifest (e.g. 2-3 IHE entries only). Edit `manifest.json` to comment out or remove entries you do not want to generate.
2. The Orchestrator writes a `dispatch-plan.md` and requests approval before spawning workers.
3. Review the plan — check entry counts, output directories, and which workers will activate.
4. Approve to proceed, or abort to refine the manifest.

## Single-worker smoke test

To test one worker in isolation (e.g. IHE Worker with 2 entries):

1. Trim `manifest.json` to keep only the IHE category with 2 entries.
2. Run the council.
3. Verify output files exist in `corpus/IHE/` with correct structure (H1, H2 >= 4, footer metadata).
4. Ingest the output:
   ```powershell
   cd src\EpdKnowledge.Ingestion
   dotnet run -- --ingest ..\..\corpus\IHE
   ```
5. Verify chunks in Qdrant via the `SearchInternalKnowledge` MCP tool.

## Post-run ingestion

After a full council run produces files across all categories:

```powershell
cd src\EpdKnowledge.Ingestion
dotnet run -- --ingest ..\..\corpus
```

The `IngestionPipeline.InferLayer` method maps directory prefixes to the correct `Layer` enum:

| Directory | Layer |
|-----------|-------|
| `standards/` | Standard |
| `IHE/` | Standard |
| `FHIR/` | Standard |
| `legal/` | Law |
| `internal/` | Shared |
| `config/` | Shared |
| `community/` | Community |
| (other) | Shared (fallback) |

## Manifest schema

See `manifest.json` for the full structure. Each category block contains:

- `worker` — name of the worker agent prompt file (without `.md`)
- `output_dir` — target directory under `corpus/`
- `chunker` — chunker profile hint (informational)
- `entries[]` — array of items to generate, each with `id`, `name`, `output_file`, `sources`, and category-specific fields

## Differences from `corpus-gen-cli`

| Aspect | `corpus-gen-cli` (deliberative) | `corpus-gen-dispatch` (this) |
|--------|-------------------------------|------------------------------|
| Output | `decision.md` (text) | `.md` corpus files + `resources.md` |
| Teammates | Analyst, Architect, QA, Devil's Advocate | 5 domain workers |
| Rounds | up to 4 (consensus-seeking) | max 2 (generate + rework) |
| Response format | Vote / Reasoning / Details | Generation Report (structured) |
| Isolation | none | `worktree` per worker |
