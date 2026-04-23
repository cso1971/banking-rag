---
name: story-refinement
description: "Story gap analysis and refinement for EPD Knowledge RAG (RAG-EPD): draft deliberation output → self-contained C#-oriented stories. Use when the Story Analyst identifies gaps, prioritizes refinement, or assembles stories for dotnet/Qdrant/MCP/ingestion work."
---

# Story Refinement — Gap Analysis and Assembly

Use this skill when analyzing deliberation output and producing refined, self-contained stories.

**This Stage 1 model** reads deliberation files only from  
`council-models/hub-and-spoke-rag/council-log/analizza-questo-piano-per-integrare-nel-corpus-le-risorse-fhir-c-repos-rag-epd-d-10d2c671` (relative to `council-console/`). The console topic is for output slug only.

---

## Gap Analysis Framework

When reading a draft story, systematically check for these gap categories:

### 1. Code Reference Gaps

**Pattern**: story mentions source code but doesn't include it.

| Signal | Example | What's needed |
|--------|---------|---------------|
| File + line reference | "see `QdrantSearchService.cs:40-95`" | Full method + dependent types inlined |
| Type name without definition | "uses `ChunkMetadata`" | Complete record/class definition |
| Algorithm description without code | "embedding adds E5 prefix" | Actual prefix logic from code or doc-quoted spec |
| "Similar to" comparison | "similar to IngestionPipeline" | The actual pipeline code for comparison |

**Resolution**: assign to Code Archaeologist with specific file paths and line ranges.

### 2. Test Vector Gaps

**Pattern**: story has test tables with incomplete data.

| Signal | Example | What's needed |
|--------|---------|---------------|
| Placeholder values | `<compute>`, `TBD`, `...` | Actual computed values |
| Missing edge cases | Only happy path vectors | Boundary conditions, error inputs |
| No expected errors | Missing error message text | Exact error messages from source |

**Resolution**: assign to Code Archaeologist to trace logic and compute values.

### 3. Acceptance Criteria Gaps

**Pattern**: criteria are vague or incomplete.

| Signal | Example | What's needed |
|--------|---------|---------------|
| Vague error handling | "handles errors gracefully" | MCP error payload, exception type, or HTTP status if console in scope |
| Missing edge cases | Only happy path criteria | Qdrant down, empty index, invalid `layer` filter, ONNX load failure |
| No tool contract | "search works" | Tool name, arguments, response shape, empty-result behavior |
| No file paths | "registers the tool" | Exact `.cs` path and registration site |

**Resolution**: fill from `decision.md` architectural decisions + source code patterns.

### 4. Implementation Task Gaps

**Pattern**: tasks are too high-level to act on.

| Signal | Example | What's needed |
|--------|---------|---------------|
| No file names | "update the relevant module" | Specific file to create/modify |
| No approach specified | "add reranker" | ONNX session options, where model loads, test approach |
| Missing steps | "add MCP tool" | Handler class, registration, contract tests step-by-step |
| No test guidance | Task without verification | `dotnet test`, Testcontainers, or scripted check |

**Resolution**: fill from source code analysis + architectural decisions.

### 5. Missing Stories

**Pattern**: `decision.md` describes work that has no expanded story.

**Detection**: compare the story list in `decision.md` with files in `stories/`. Any story mentioned in the decision but without an expanded `.md` file is missing.

**Resolution**: generate the missing story using:
- The summary in `decision.md`
- Relevant sections from round logs (where the story was discussed)
- Code Archaeologist's excerpts from the relevant source files

---

## Refinement Priority

When multiple gaps exist, prioritize:

1. **Missing stories** — highest priority, they represent entire unrefined work items
2. **Missing code references** — without these, the story is not self-contained
3. **Incomplete test vectors** — implementer can't verify their work
4. **Vague acceptance criteria** — can lead to wrong implementation
5. **High-level tasks** — less critical if criteria and code are solid

---

## Story Assembly Checklist

When assembling a refined story from teammate contributions:

- [ ] User story follows "As a [specific role], I want [capability], So that [benefit]"
- [ ] Context section links to the council decision and explains why this story exists
- [ ] ALL code excerpts from Code Archaeologist are inlined with source annotations
- [ ] ALL test vectors have actual values (no placeholders)
- [ ] Acceptance criteria are specific (MCP/Qdrant/dotnet/Docker as appropriate; HTTP/JSON only if console scope)
- [ ] Implementation tasks name specific `.cs` files / projects and approaches
- [ ] Dependencies on other stories are explicit with reasons
- [ ] **Projects affected** are listed (`EpdKnowledge.Core`, `.Ingestion`, `.Service`, …)
- [ ] Acceptance Gate's feedback is addressed (all Critical checks pass)
- [ ] Known Gaps section exists if any gaps couldn't be resolved

---

## Numbering Convention

- Preserve original story numbers from the deliberation (01, 02, ...)
- New stories (generated for missing items) get the next sequential number
- If the deliberation had stories 01-05 and you generate 2 new ones, they become 06 and 07
- Never renumber existing stories — downstream references may depend on them

---

## Story Independence Assessment

For each story, evaluate:

| Question | If YES | If NO |
|----------|--------|-------|
| Can this story be implemented without any other story being done first? | Mark as independent | List explicit dependencies |
| Does this story modify files that another story also modifies? | Note the overlap for dependency-mapper in Stage 2 | Mark as independent |
| Does this story produce artifacts (types, interfaces, config) that other stories consume? | It's a foundation story — should be implemented first | Normal priority |
