---
name: story-writing-rag
description: >-
  User stories, INVEST principles, acceptance criteria, and epic decomposition for
  EPD Knowledge RAG topics (.NET 9, Qdrant, ONNX, MCP StreamableHTTP, ingestion,
  corpus generation dispatch). Use when the Product Analyst (or any agent) writes
  or reviews requirements for MCP tools (SearchInternalKnowledge, GetTransactionContext,
  VerifyBoundaryCompliance), corpus curation and multi-category generation (IHE, FHIR,
  legal, internal, config), deployment, or developer-facing knowledge workflows.
  Roles: EPD Developer, Knowledge Curator, Platform Engineer, Team Lead / Reviewer.
---

# Story Writing — EPD Knowledge RAG

Use this skill for requirements work on the **EPD Knowledge RAG** product: MCP tools over StreamableHTTP, ingestion, embeddings, Qdrant, corpus generation (including the dispatch council pattern), and how developers and curators interact with the system.

Ground examples in `AGENTS.md`, `Docs/EPD Knowledge RAG.md`, and the repo layout under `RAG-EPD/`.

---

## User story format

```
As a [role],
I want [capability],
So that [benefit].
```

### Rules

- **Role** must be a **RAG-EPD role** (see table below) — not generic "user" or "admin"
- **Capability** is a single outcome the stakeholder can recognize (tool behavior, corpus workflow, operational guarantee)
- **Benefit** states why it matters (faster accurate answers, safer indexing, reliable nightly ingest, reviewable compliance)
- If there is no clear benefit, it is probably a **task** — merge into a story that delivers visible value

### Good examples

**Developer-facing:**
```
As an EPD Developer,
I want SearchInternalKnowledge to accept optional filters for layer and contentType,
So that I can narrow results to shared-layer specs when debugging FHIR facade behavior
without wading through unrelated multitenant documentation.
```

**Curator-facing (dispatch pattern):**
```
As a Knowledge Curator,
I want the IHE Worker to generate one markdown file per transaction with 5–8 H2 sections
and metadata footers (Transaction, Layer, ContentType),
So that the ingestor produces correctly tagged chunks without manual post-editing.
```

**Platform-facing:**
```
As a Platform Engineer,
I want the /health endpoint to report corpus freshness (stale if >48h since last ingestion),
So that monitoring can alert the team when the nightly CronJob fails silently.
```

---

## Domain roles (use these names in stories)

| Role | Who they are | Typical story focus |
|------|-------------|---------------------|
| **EPD Developer** | Uses Claude Code / Copilot with MCP daily | Tool inputs/outputs, relevance of chunks, transaction context before coding, boundary checks in review |
| **Knowledge Curator** | Owns what is indexed and how it is classified | Corpus folder layout, metadata accuracy, `resources.md`, exclusion of secrets/patient data, freshness, dispatch council workers |
| **Platform Engineer** | Runs AKS, Docker, CronJob, storage | Qdrant PVC, image builds, StreamableHTTP endpoint reachability, ingestion schedule, resource limits, health probes |
| **Team Lead / Reviewer** | Drives spec compliance and cross-layer risk | Deterministic transaction bundles, `VerifyBoundaryCompliance` coverage, traceability from chunk to source |

---

## INVEST principles (with RAG-EPD examples)

### I — Independent

Stories should be implementable with minimal blocking order.

- **Good**: "Add Markdown chunker for `corpus/internal`" and "Expose GetTransactionContext for ITI-18" can proceed in parallel if collection schema is stable
- **Bad**: "Add field to ChunkMetadata" as a standalone story — fold into the first feature that needs it unless it is a deliberate migration epic
- **Dependencies**: State them explicitly ("requires Qdrant collection v1 with `transaction` payload field")

### N — Negotiable

Intent (what/why) is fixed; implementation (how) is negotiable.

- Acceptance criteria specify **observable behavior**, not internal class names
- Stack choices (xUnit vs NUnit) belong to the team — stories state **verifiable outcomes**

### V — Valuable

Every story delivers identifiable value to a named role.

- **Valuable**: "As a Team Lead, I want GetTransactionContext to return spec + internal reference + edge cases for ITI-43 in the shared layer, so that reviews consistently cite the same bundle."
- **Not a story alone**: "Refactor OnnxEmbeddingService constructor" — attach to a value story (e.g. correct E5 prefixes or startup failure diagnostics)

### E — Estimable

Scope must be clear enough to size.

- If estimation fails, add a **spike** ("time-boxed prototype: verify cross-encoder reranker improves nDCG on 10 golden queries")

### S — Small

Fits roughly **one iteration** (often 1–5 days).

- **Epic-sized**: "Complete ingestion for all IHE volumes" — decompose by transaction group or chunker
- **Task-sized**: "Add one NuGet reference" — not a story

### T — Testable

Acceptance criteria must be **checkable** (automated test, scripted CLI, or explicit manual protocol).

- If a criterion cannot fail in a defined way, rewrite it

---

## Acceptance criteria

### Given / When / Then (preferred)

```
Given the MCP server is running with a Qdrant collection containing
  at least one chunk tagged layer=shared and transaction=ITI-18
When the client invokes GetTransactionContext with transactionId=ITI-18 and layer=shared
Then the response includes:
  - at least one chunk with content_type spec
  - at least one chunk with content_type reference_impl or edge_case when present
And every returned chunk includes transaction=ITI-18 in metadata
And results are ordered: Spec → ReferenceImpl → EdgeCase → Decision
And total results ≤ 20
```

### Checklist style

```
Acceptance Criteria:
- [ ] SearchInternalKnowledge returns ≤5 chunks after rerank when topK configured to 5
- [ ] Missing Qdrant connectivity surfaces ToolErrorResponse (not empty success)
- [ ] Ingestion skips unchanged files based on .ingestion-state.json and logs counts per stage
- [ ] Embeddings use passage: prefix for indexed text and query: prefix for search queries
- [ ] DataPolicyEnforcer rejects chunks containing AHV numbers (756.XXXX.XXXX.XX pattern)
```

### Quality rules

| Dimension | Good | Bad |
|-----------|------|-----|
| Specific | "Returns chunks with `cross_boundary: true` when boundary=token_propagation" | "Boundary tool works" |
| Measurable | "Ingestion processes 100 markdown files in under 2 minutes on CI hardware" | "Ingestion is fast" |
| Testable | "Deterministic point ID for same content hash on two runs" | "Deduplication is solid" |
| Error-aware | "Invalid layer returns `ToolErrorResponse { Code: INVALID_PARAMETER }`" | "Handles errors gracefully" |

### RAG-specific patterns to spell out

**MCP tools**
- Parameter names and allowed enumerations (`layer`, `contentType`, `boundary`, `transactionId`)
- Error shape: `ToolErrorResponse { Error, Code }` with code `INVALID_PARAMETER`
- Transport: StreamableHTTP at `POST /mcp` (not SSE)
- Health dependency: tools check Qdrant health before querying

**Ingestion**
- Input root (`corpus/`), supported extensions (`.md`, `.markdown`)
- Idempotency via deterministic UUIDv5 point IDs
- Orphan cleanup behavior (tracked files removed from disk → points deleted)
- Data policy enforcement (regex exclusion patterns)
- Batch size (50 chunks per embed+upsert batch)

**Corpus generation (dispatch pattern)**
- Worker produces files in `corpus/{category}/`
- Each file: single H1, ≥4 H2 sections, metadata per H2 (Transaction, Layer, ContentType)
- Orchestrator validates cross-category references
- `resources.md` assembled from worker metadata

**Search quality**
- Tie to **golden queries** or fixtures: e.g. "For query GQ-02, top result has `transaction=IUA-token`"
- Reranker behavior: cross-encoder enabled → different ordering than NoOp

### Minimum per story

- At least **2** criteria (happy path + failure or edge)
- Prefer **3–5** for tools and pipelines

---

## Epic decomposition

### Workflow-based

```
Curate corpus → generate via dispatch → ingest via CronJob → developer queries in IDE → lead reviews with boundary tool
```

### Patterns

| Pattern | RAG-EPD example |
|---------|-----------------|
| Workflow step | Corpus generation → ingestion → search → review |
| By role | Curator dispatch workers vs engineer CronJob reliability |
| By content class | IHE chunker epic vs legal chunker epic vs FHIR profile epic |
| By category (dispatch) | IHE Worker → FHIR Worker → Legal Worker → Internal Worker → Config Worker |
| Happy path then edge | Successful MCP search → Qdrant down → malformed filters |

### Example epic sketch

```
Epic: Multi-category corpus generation (dispatch pattern)

Story 1: IHE Worker generates transaction spec files
  As a Knowledge Curator, I want the IHE Worker to produce one markdown file per
  manifest transaction in corpus/IHE/ with correct metadata footers,
  so that the ingestor creates properly tagged chunks without manual intervention.

Story 2: FHIR Worker generates CH-EPR profile docs
  As a Knowledge Curator, I want the FHIR Worker to produce one file per
  CH-EPR StructureDefinition in corpus/FHIR/ with Must-Support elements
  and ValueSet references, so that developers can search for profile constraints.

Story 3: Orchestrator validates cross-category references
  As a Knowledge Curator, I want the Orchestrator to verify that every
  FHIR profile referenced in IHE transaction docs exists in corpus/FHIR/,
  so that cross-references don't lead to missing context in search results.

Story 4: Extended layer inference for new categories
  As a Platform Engineer, I want the MarkdownChunker to infer Layer.Standard
  for corpus/IHE/ and corpus/FHIR/ paths, and Layer.Shared for corpus/config/,
  so that the new category folders are ingested with correct metadata.
```

### Anti-patterns

| Anti-pattern | Fix |
|--------------|-----|
| Technical-only slices ("add DTO") | Merge into a behavior story |
| Mega-epic ("all MCP tools + all chunkers + dispatch") | Decompose by tool, corpus class, or worker |
| Hidden dependency on schema change | Explicit migration or ordering note |
| "Generic user" stories | Use EPD Developer / Knowledge Curator / Platform Engineer / Team Lead |

---

## Cross-component awareness

Stories should stay **behavior-first**. For planning impact, note which parts of the solution may touch:

| Change type | Likely areas |
|-------------|-------------|
| New or changed MCP tool | `EpdKnowledge.Service/Tools/`, possibly `Core/Search/` |
| Search/rerank behavior | `Core/Reranking/`, `Core/Search/`, Service DI wiring |
| New document type or chunker | `Ingestion/Chunkers/` + `IngestionPipeline` layer inference |
| Schema / metadata | `Core/Models/`, ingestion upsert, possibly reindex epic |
| New corpus category | Dispatch worker prompt, `MarkdownChunker` path mapping, ingestion test fixtures |
| Deploy / ops | `docker-compose.yml`, `k8s/`, CronJob schedule, health endpoints |

Acceptance criteria describe **stakeholder-visible** results; internal layering is for Architect / QA collaboration.

---

## Story writing checklist

- [ ] Role is one of: EPD Developer, Knowledge Curator, Platform Engineer, Team Lead / Reviewer
- [ ] INVEST satisfied
- [ ] ≥2 acceptance criteria; behavioral and testable
- [ ] MCP stories name parameters, enums, error codes, and transport (StreamableHTTP)
- [ ] Ingestion stories mention idempotency, data policy, orphan cleanup where applicable
- [ ] Corpus generation stories reference the dispatch pattern (worker, category, validation)
- [ ] No "generic user" stories; no pure refactors without user-visible effect
- [ ] Dependencies on metadata schema or corpus layout are explicit
- [ ] Epic slices deliver incremental value (something demoable after each story)
