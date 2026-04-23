---
name: dependency-analysis
description: "Dependency graphs for RAG-EPD Stage 2 tasks — Core, Ingestion, Service, Docker. Use when the Dependency Mapper builds execution order, phases, critical path, or resolves circular deps for .NET/MCP/Qdrant work."
---

# Dependency Analysis — Execution Order and Parallelism

Use this skill when building dependency graphs for decomposed task sets.

Stage 1 input for this pipeline configuration:  
`council-models/story-refinement-pipeline/stage-1-refinery/council-log/fai-refinement-di-c-repos-rag-epd-ai-dlc-council-console-council-models-hub-and-f2a7d431`.

---

## Dependency Types

### Data Dependency

Task B uses something that Task A creates (type, function, module, file).

```
S01/T01 creates: tests/fixtures/CorpusFixture.cs
S01/T03 imports: same fixture project

Edge: S01/T01 → S01/T03 (data: shared test fixture)
```

### File Conflict

Two tasks modify the same file. They must be sequential to avoid merge conflicts.

```
S04/T02 modifies: src/EpdKnowledge.Service/Program.cs (register tool A)
S04/T03 modifies: src/EpdKnowledge.Service/Program.cs (register tool B)

Edge: S04/T02 → S04/T03 (file conflict: Program.cs)
```

**Resolution**: order by logical dependency (routes before middleware that uses them).

### Cross-Story Dependency

A task in Story B assumes something from Story A exists.

```
S02/T01 creates: EpdKnowledge.Service.csproj + host
S04/T01 adds: MCP tool classes under Service

Edge: S02/T01 → S04/T01 (cross-story: host must exist before tools)
```

### Test Dependency

Test task needs the implementation it's testing to exist.

```
S01/T02 creates: OnnxEmbeddingServiceTests.cs
S01/T02 tests: OnnxEmbeddingService.cs (already in repo)

No edge needed — the type under test already exists.
```

But:
```
S02/T02 creates: QdrantSearchService.cs
S02/T03 creates: QdrantSearchServiceTests.cs

Edge: S02/T02 → S02/T03 (test dependency)
```

---

## Graph Construction Algorithm

1. **Inventory**: list all tasks with their creates/modifies/reads sets
2. **Edge detection**: for each pair of tasks, check all dependency types
3. **Transitive reduction**: remove edges that are implied by transitivity (A→B→C means A→C is redundant)
4. **Phase grouping**: tasks with no incoming edges form Phase 1; remove them, repeat for Phase 2, etc.
5. **Critical path**: the longest chain of sequential tasks (determines minimum execution time)

---

## Phase Grouping

### Rules

1. **Phase 1**: all tasks with zero incoming dependencies
2. **Phase N+1**: all tasks whose dependencies are ALL in Phase N or earlier
3. Tasks in the same phase CAN run in parallel
4. Tasks in different phases MUST run sequentially (Phase 1 before Phase 2, etc.)

### Example

```
Dependencies:
  S01/T01 → S01/T02
  S01/T01 → S02/T01
  S02/T01 → S02/T02
  S01/T02 → S04/T01

Phase 1: S01/T01 (no deps)
Phase 2: S01/T02, S02/T01 (both depend only on Phase 1)
Phase 3: S02/T02, S04/T01 (depend on Phase 2)
```

---

## Common patterns in RAG-EPD tasks

### Foundation pattern

Core models + test project often land in Phase 1; Service work may depend on Core; Ingestion can parallel Service if no shared files conflict.

```
Phase 1: S01/T01 (`ChunkMetadata` + tests)
Phase 1: S02/T01 (Qdrant collection helper + Testcontainers)  ← if no file conflict with S01
Phase 2: S01/T02 (OnnxEmbeddingService) — needs types from S01/T01
Phase 2: S03/T01 (first MCP tool) — needs search/embedding from prior stories
```

### Shared types pattern

If multiple stories need the same DTOs/metadata, create them in the earliest task.

```
S01/T01 creates: ChunkMetadata.cs, SearchFilter.cs
S02/T01 uses: ChunkMetadata (ingestion upsert)
S03/T01 uses: SearchFilter (MCP tool)

→ S01/T01 is Phase 1; S02/S03 first tasks are Phase 2+
```

### Parallel stories pattern

Stories touching **disjoint** project folders can start in parallel.

```
S01 touches: src/EpdKnowledge.Core/
S02 touches: src/EpdKnowledge.Ingestion/ only
S03 touches: docker-compose + k8s only

→ S01/T01, S02/T01, S03/T01 can be Phase 1 if no shared file edits
```

---

## Circular Dependency Resolution

### Detection

If you can reach a task from itself by following dependency edges, there's a cycle.

### Common causes and fixes

| Cause | Example | Fix |
|-------|---------|-----|
| **Mutual type dependency** | A defines TypeX using TypeY; B defines TypeY using TypeX | Extract both types into a shared Task 0 |
| **Test + implementation interleave** | Implementation needs test helper; test helper needs the implementation | Create test helper first (mock-based, no real impl dependency) |
| **Feature + config** | Feature needs new config field; config validator needs to know about the feature | Add config field first (with validator), then implement feature |

### Resolution template

```
BEFORE (circular):
  S01/T03 → S02/T01 (needs shared types)
  S02/T01 → S01/T03 (needs test infrastructure)

AFTER (resolved):
  NEW S00/T01: Create shared types + test infrastructure
  S01/T03 → S00/T01
  S02/T01 → S00/T01
```

---

## Execution Order Document Format

```markdown
# Execution Order

## Overview

- **Total tasks**: {N}
- **Phases**: {N}
- **Critical path length**: {N} tasks
- **Maximum parallelism**: {N} tasks in Phase {M}

## Phase Diagram

### Phase 1 — Foundation (no dependencies)
| Task ID | Story | Title | Creates |
|---------|-------|-------|---------|
| S01/T01 | Core models | ChunkMetadata + tests | `.cs` under Core |
| S02/T01 | Docker | Qdrant compose | `docker-compose.yml` |

### Phase 2 — Core Implementation (depends on Phase 1)
| Task ID | Story | Title | Depends on | Creates |
|---------|-------|-------|-----------|---------|
| S01/T02 | Core | Embedding service tests | S01/T01 | `OnnxEmbeddingServiceTests.cs` |
| S02/T02 | Service | First MCP tool | S02/T01 | `SearchInternalKnowledgeTool.cs` |

...

## Critical Path

S01/T01 → S01/T02 → S01/T03 → S04/T02 → S04/T05

{N} sequential tasks — minimum {N} Claude Code invocations regardless of parallelism.

## Parallel Execution Opportunities

- Phase 1: {N} tasks can run simultaneously
- Phase 2: {N} tasks, {M} are independent
- Total time savings vs sequential: ~{percent}%
```
