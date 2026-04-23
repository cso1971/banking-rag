# RAG vs Generalist — dispatch council

Dispatch (fan-out / fan-in) council that automates the three-step RAG-vs-generalist comparison for every prompt in `Docs/where-rag-wins/prompt-for-comparison.md` that has no comparison folder yet.

Same infrastructure as [`corpus-gen-dispatch/`](../corpus-gen-dispatch/). Produces artefacts; does **not** deliberate.

## Layout

| Path | Purpose |
|------|---------|
| `CLAUDE.md` | Shared protocol + project context (loaded by all agents) |
| `CONTEXT.md` | Short focal anchor |
| `council.config.json` | Agent roster, per-agent model overrides, additionalDirs → RAG-EPD root |
| `agents/orchestrator.md` | Auto-scan, dispatch, scorecard update |
| `agents/rag-responder.md` | MCP-driven RAG response |
| `agents/generalist-responder.md` | Tool-free generalist baseline |
| `agents/judge.md` | Blind 1–10 scorer |
| `council-log/` | Run output |

## Run

Point your Council Console launcher at:

```text
council-models/rag-vs-generalist-dispatch/council.config.json
```

(Path relative to `council-console/`.)

In the Council Console UI, set **Config path** to that value when the server's project root is `council-console/`.

**Topic (operator input)**: "Run comparisons for all missing prompts in `Docs/where-rag-wins/prompt-for-comparison.md`."

The Orchestrator will auto-scan, propose a queue, and request plan approval before dispatching.

## `additionalDirs`

Paths are relative to this folder (the directory containing `council.config.json`):

- `../../../../` — RAG-EPD repository root (`Docs/`, `src/`, `corpus/`, etc.)

## First-run smoke test

To dry-run against a single prompt:

1. Temporarily comment out or remove from `Docs/where-rag-wins/prompt-for-comparison.md` all `### X.Y` headings except the target one (e.g. section 3.1).
2. Launch the council.
3. Verify the three files under `Docs/where-rag-wins/<slug>/` and the appended scorecard row.
4. Restore `prompt-for-comparison.md` before the full run.

## MCP requirements

The RAG Responder needs `mcp__epd-knowledge__*` tools available to the Claude Code subagent. These are provided by the EPD Knowledge MCP server (see `src/EpdKnowledge.Service`). Ensure the server is reachable (default dev port 5095, prod 5050) before launching.

If Council Console scopes MCP servers per council model, add a local `.mcp.json` in this folder declaring the `epd-knowledge` server. For the first run, assume repo-level MCP config propagates; if the RAG Responder reports `FAILED` with an MCP-access error, add the `.mcp.json` as a follow-up.
