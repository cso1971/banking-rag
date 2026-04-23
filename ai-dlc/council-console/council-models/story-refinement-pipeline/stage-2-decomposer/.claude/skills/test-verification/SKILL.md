---
name: test-verification
description: "Verification for RAG-EPD task prompts: dotnet build/test, Qdrant/Docker health, MCP handler tests, optional Council Console curl. Use when the Test Verifier defines commands and expected output for Stage 2 tasks."
---

# Test Verification — Proving Tasks Are Done

Use this skill when defining verification commands for decomposed task prompts.

Stage 1 stories for this Stage 2 configuration live under  
`council-models/story-refinement-pipeline/stage-1-refinery/council-log/fai-refinement-di-c-repos-rag-epd-ai-dlc-council-console-council-models-hub-and-f2a7d431`.

---

## Verification Principle

Every task must have a command that answers: "Did this task produce the correct result?"

The command must be:
- **Automated**: no manual inspection
- **Reproducible**: same result every time on the same code
- **Isolated**: doesn't depend on other tasks' verification having run
- **Fast**: completes in under 60 seconds (preferably under 10)

---

## Verification patterns by task type

### RAG-EPD — .NET (default)

Most tasks should verify with:

```bash
dotnet build {path/to/Project.csproj}
dotnet test {path/to/Project.Tests.csproj} [--filter ...]
```

State **expected**: `Build succeeded`, `0 Error(s)`, `Failed: 0` in test summary.

### TypeScript / Node (only if the story touches `ai-dlc/council-console/`)

#### New module or function

```bash
# 1. Type check passes
npx tsc --noEmit

# 2. Tests pass (if tests are part of this task)
npx vitest run src/shared/__tests__/config-loader.test.ts
```

**Expected output template**:
```
✓ src/shared/__tests__/config-loader.test.ts (12 tests)
 Tests  12 passed (12)
```

#### Modified module

```bash
# 1. Type check still passes
npx tsc --noEmit

# 2. Existing tests still pass + new tests pass
npx vitest run src/shared/__tests__/config-loader.test.ts
```

**Expected**: same or higher test count, zero failures.

#### Test-only task

```bash
npx vitest run src/shared/__tests__/config-loader.test.ts --reporter=verbose
```

**Expected**: specific test names listed, all passing. Example:
```
 ✓ loadConfig > returns typed CouncilConfig for valid JSON
 ✓ loadConfig > throws ConfigError for missing maxRounds
 ✓ loadConfig > throws ConfigError for malformed JSON
 ✓ toSlug > normalizes basic text
 ✓ toSlug > handles accented characters
 ✓ toSlug > truncates long text to 80+8 chars
```

### .NET tasks

#### New project scaffold

```bash
dotnet build src/CouncilConsole.Server/CouncilConsole.Server.csproj
```

**Expected**:
```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

#### Ported logic with tests

```bash
dotnet test src/CouncilConsole.Server.Tests/ --verbosity normal
```

**Expected**:
```
Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12
```

#### Specific test class

```bash
dotnet test src/CouncilConsole.Server.Tests/ --filter "FullyQualifiedName~ConfigLoaderTests"
```

### JavaScript/Node.js tasks (shim, scripts)

#### Script execution

```bash
echo '{"configPath":"test","topic":"test"}' | node src/council-console-server/shim/claude-shim.js 2>/dev/null; echo "Exit: $?"
```

**Expected**: specific exit code and/or output format.

#### Module import check

```bash
node -e "import('./src/council-console-server/shim/claude-shim.js').then(() => console.log('OK')).catch(e => { console.error(e.message); process.exit(1) })"
```

### Build and type check tasks

#### Full type check

```bash
npx tsc --noEmit 2>&1 | tail -1
```

**Expected**: no output (clean) or specific expected output.

#### .NET build

```bash
dotnet build --no-restore 2>&1 | grep -E "(Build succeeded|Error)"
```

### Integration / API tasks

#### Health check

```bash
curl -sf http://localhost:8002/health | jq -r .status
```

**Expected**: `ok`

#### Route exists and responds correctly

```bash
curl -sf -X POST http://localhost:8002/council/start \
  -H "Content-Type: application/json" \
  -d '{"topic":"verify","configPath":"council-models/hub-and-spoke-console/council.config.json"}' \
  -o /dev/null -w "%{http_code}"
```

**Expected**: `201` (or `400` for specific error test)

#### Error response shape

```bash
curl -sf -X POST http://localhost:8002/council/start \
  -H "Content-Type: application/json" \
  -d '{}' 2>&1 | jq -r .error
```

**Expected**: `topic is required`

---

## Expected Output Specification

### Be specific about counts

```
# Good
Expected: 12 tests passed, 0 failed

# Bad
Expected: tests pass
```

### Be specific about output format

```
# Good
Expected output contains: "Build succeeded" and "0 Error(s)"

# Bad
Expected: build works
```

### Handle non-deterministic output

Some verification output varies (timestamps, UUIDs). Specify what to check:

```
# Good
Expected: response body has fields: runId (UUID string), streamUrl (string starting with /council/stream/), speakers (array of 4 strings)

# Bad
Expected: response body matches exact JSON
```

---

## Failure Indicators

For each verification, also define what failure looks like:

| Verification type | Success indicator | Failure indicators |
|-------------------|-------------------|-------------------|
| `dotnet build` | "Build succeeded" | "Build FAILED", "error CS" |
| `dotnet test` | "Failed: 0" / "Passed!" | "Failed!", non-zero failed count |
| `curl` (Qdrant / health) | HTTP 200, expected body | connection refused, wrong port |
| `vitest` / `tsc` | (console-only scope) | "FAIL", "error TS" |

---

## Untestable Task Patterns

Some tasks resist automated verification. Handle them:

### UI-only (Council Console — rare in RAG pipeline)

Use manual or Playwright only when the story explicitly changes `council-console-ui`.

### Claude / real MCP against VPN

```
Verification: Unit test with mocked `IQdrantClient` or handler-only test.
Do not require live Anthropic API or production VPN in CI.
```

### Docker image / Qdrant

```bash
docker compose build qdrant 2>&1 | tail -5
```

**Expected**: build success or image pull OK; document if Qdrant is `pull` only.

---

## Verification Prerequisites

Always document what must be true before the verification command works:

| Prerequisite | Example |
|-------------|---------|
| **Dependencies restored** | `dotnet restore` on solution |
| **Build completed** | `dotnet build` for affected `.csproj` |
| **Qdrant running** | For integration tests: `docker compose up -d qdrant` |
| **ONNX models present** | Optional: `RUN_ONNX_TESTS=1` or skip trait |
| **Config file exists** | e.g. `council.config.json` only for console-scoped stories |

Include prerequisites in the task prompt's Verification section:

```markdown
## Verification

**Prerequisites**: `dotnet restore` completed; no Qdrant required (unit test).

```bash
dotnet test src/EpdKnowledge.Core.Tests/EpdKnowledge.Core.Tests.csproj --filter FullyQualifiedName~ChunkMetadata
```
```
