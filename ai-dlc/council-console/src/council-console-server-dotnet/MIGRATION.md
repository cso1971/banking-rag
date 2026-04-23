# Migration Guide: TypeScript to .NET Server Cutover

This document provides step-by-step procedures for migrating from the TypeScript council-console-server to the .NET implementation, including rollback procedures and validation checklists.

## Prerequisites

Before attempting the cutover, ensure all of the following are verified:

- [ ] **Characterization tests pass** against the .NET server (Story 01)
  ```bash
  cd council-console/src/council-console-server
  pnpm test:contract
  ```

- [ ] **Contract tests pass** (Story 02) — verifies `toSlug()` parity, config-loader, and prompt-composer compatibility
  ```bash
  cd council-console/src/council-console-server-dotnet
  dotnet test --filter "FullyQualifiedName~ContractTests"
  ```

- [ ] **Integration tests pass** (Story 04) — RunManager, CouncilRun, outcome detection
  ```bash
  cd council-console/src/council-console-server-dotnet
  dotnet test --filter "FullyQualifiedName~IntegrationTests"
  ```

- [ ] **Operational tests pass** (Story 05) — environment variables, graceful shutdown, logging
  ```bash
  cd council-console/src/council-console-server-dotnet
  dotnet test --filter "FullyQualifiedName~ConfigurationTests"
  ```

- [ ] **Docker image builds successfully** (Story 06)
  ```bash
  cd council-console
  docker compose --profile dotnet build
  ```

- [ ] **No active runs** — Check for running council sessions before switching
  ```bash
  curl http://localhost:8002/council/runs
  # Verify no runs have "status": "running"
  ```

## Cutover Procedure

Follow these steps to switch from the TypeScript server to the .NET server:

### Step 1: Verify Prerequisites

Ensure all prerequisites listed above are satisfied.

### Step 2: Check for Active Runs

**Important**: Active runs are stored in-memory and will be lost during the switch. Check for active runs:

```bash
curl http://localhost:8002/council/runs
```

If any run has `"status": "running"`, wait for it to complete before proceeding.

### Step 3: Stop the TypeScript Server

```bash
cd council-console
docker compose --profile ts down
```

### Step 4: Start the .NET Server

```bash
docker compose --profile dotnet up -d
```

### Step 5: Verify Health

```bash
curl http://localhost:8002/health
```

**Expected output**: `{"status":"ok"}`

### Step 6: Run Characterization Tests Against .NET Server

```bash
cd council-console/src/council-console-server
pnpm test:contract
```

All tests should pass.

### Step 7: Validate with Real Council Runs

Run at least 2 full council deliberations via the Console UI (http://localhost:3003):

1. **Run 1**: Create a council run with a test topic
   - Verify WebSocket streaming works (real-time updates in UI)
   - Verify outcome detection works (decision.md, rejection.md, or escalation.md created)
   - Verify `GET /council/run/{runId}/result` returns the outcome

2. **Run 2**: Create another council run with a different topic
   - Verify the same checks as Run 1
   - Verify council-log files are created correctly

### Step 8: Cutover Complete

If all validation steps pass, the cutover is complete. The TypeScript server code remains in the repository but is not running.

## Rollback Procedure

If issues are discovered after cutover, follow these steps to revert to the TypeScript server:

### Step 1: Stop the .NET Server

```bash
cd council-console
docker compose --profile dotnet down
```

### Step 2: Start the TypeScript Server

```bash
docker compose --profile ts up -d
```

### Step 3: Verify Health

```bash
curl http://localhost:8002/health
```

**Expected output**: `{"status":"ok"}`

### Step 4: Verify Council Log Compatibility

Both servers use the same `toSlug()` algorithm and directory format, so all `council-log/` files are compatible. No data migration is needed.

You can verify by checking that previous council runs are still accessible:

```bash
curl http://localhost:8002/council/runs
curl http://localhost:8002/council/run/{runId}/result
```

## Validation Checklist

After cutover, verify the following:

- [ ] **Health endpoint responds**: `curl http://localhost:8002/health` returns `{"status":"ok"}`
- [ ] **Characterization tests pass**: All contract tests pass against the .NET server
- [ ] **At least 2 council deliberations completed successfully**:
  - [ ] Run 1: Topic ________, Outcome ________ (decision/rejection/escalation)
  - [ ] Run 2: Topic ________, Outcome ________ (decision/rejection/escalation)
- [ ] **WebSocket streaming works**: Real-time updates appear in the Console UI during council runs
- [ ] **Outcome detection works**: Outcome files (decision.md, rejection.md, escalation.md, recommendation.md, findings.md) are created correctly
- [ ] **Result endpoint works**: `GET /council/run/{runId}/result` returns the correct outcome and round files
- [ ] **Council log compatibility**: Previous runs created by the TypeScript server are readable by the .NET server

## In-Progress Run Scenario

**Important Limitation**: If a council run is active during the cutover, that run will be lost.

### Why Runs Are Lost

- Run state is stored **in-memory only** (no persistence)
- Switching servers means the in-memory state disappears
- The run cannot be recovered after the switch

### Recommendation

Before switching servers, check for active runs:

```bash
curl http://localhost:8002/council/runs
```

If any run has `"status": "running"`, wait for it to complete before proceeding with the cutover.

### Accepted Trade-Off

Council runs typically take 3-10 minutes to complete. Operators can wait for active runs to finish before switching servers. This is an acceptable trade-off given the short duration of runs.

## toSlug Parity

Both the TypeScript and .NET servers use the **same `toSlug()` algorithm**, ensuring compatibility:

- **Same algorithm**: Both implementations produce identical slugs for the same input
- **Same directory format**: Both servers read/write to the same `council-log/{topicSlug}/` directories
- **No data migration needed**: All council-log files are compatible between servers
- **Bidirectional compatibility**: Runs created by the TypeScript server can be read by the .NET server, and vice versa

This parity is verified by Story 02's contract tests, which ensure both implementations produce identical slugs.

## Docker Compose Profile Usage

The migration uses Docker Compose profiles to switch between servers:

- **TypeScript server**: `docker compose --profile ts up` (or `docker compose up` — default profile)
- **.NET server**: `docker compose --profile dotnet up`

Both services bind to port 8002, so they **cannot run simultaneously**. Always stop one before starting the other.

## Troubleshooting

### Health Check Fails

If `curl http://localhost:8002/health` fails:

1. Check container logs: `docker compose --profile dotnet logs`
2. Verify the container is running: `docker compose --profile dotnet ps`
3. Check for port conflicts: `netstat -an | grep 8002` (Linux) or `netstat -an | findstr 8002` (Windows)

### Characterization Tests Fail

If contract tests fail against the .NET server:

1. Verify the .NET server is running and healthy
2. Check that the test suite is configured to target `http://localhost:8002`
3. Review test output for specific failures
4. Consider rolling back to TypeScript server if critical issues are found

### Council Log Files Not Found

If outcome files are not created:

1. Verify `COUNCIL_CONSOLE_ROOT` is set correctly in the .NET container
2. Check volume mounts in `docker-compose.yml`
3. Verify the council config path is correct
4. Check container logs for errors during council run execution

## Additional Notes

- The TypeScript server code remains in the repository during and after migration
- Both servers can coexist in the codebase — only one runs at a time via Docker Compose profiles
- No database or file system migration is required — all data is compatible
- The React UI (council-console-ui) requires no changes — it works with both servers
