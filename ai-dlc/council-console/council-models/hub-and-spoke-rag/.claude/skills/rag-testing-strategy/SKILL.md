---
name: rag-testing-strategy
description: >-
  Testing strategy for EPD Knowledge RAG on .NET 9: xUnit test projects with
  Testcontainers.Qdrant, FakeEmbeddingService for deterministic hash-based vectors,
  golden query regression tests (10 parameterized queries in golden-queries.json),
  cross-encoder reranker unit tests (truncation, logit combination, token-type IDs),
  data-policy enforcement tests (AHV numbers, secrets detection), ingestion pipeline
  integration tests (idempotency, orphan cleanup), and MCP tool integration tests
  (SearchInternalKnowledge, GetTransactionContext, VerifyBoundaryCompliance).
  Use when designing test plans, acceptance criteria, or test implementation for
  Core, Ingestion, or Service projects.
---

# RAG-EPD — Testing Strategy

Use this skill when defining **how** to verify the EPD Knowledge RAG system. It complements `rag-epd-architecture` (what to build) and `story-writing-rag` (how to phrase testable acceptance criteria).

---

## Test infrastructure (current state)

| Component | Choice | Notes |
|-----------|--------|-------|
| Framework | **xUnit** | `[Fact]`, `[Theory]`, `[Trait("Category", "...")]` |
| Container | **Testcontainers.Qdrant** | Ephemeral Qdrant per test class via `IAsyncLifetime` |
| Fake embeddings | **FakeEmbeddingService** | Deterministic hash-based 768D vectors, normalized, no ONNX dependency |
| ONNX tests | Conditional skip | `[Fact(Skip = "Requires ONNX model files...")]` or `[Trait("Category", "ONNX")]` |
| Golden queries | **golden-queries.json** | 10 parameterized queries (EN + DE) with expected transaction/layer/rank |

### Project layout

```
tests/
├── EpdKnowledge.Tests.Unit/              ← 8 classes, ~28 tests, no Docker
│   ├── MarkdownChunkerTests.cs           ← H2 splitting, breadcrumbs, content hash
│   ├── ChunkValidatorTests.cs            ← Required fields, enum validation
│   ├── DataPolicyEnforcerTests.cs        ← Regex patterns (password, AHV, API key)
│   ├── DeterministicIdTests.cs           ← SHA256→GUID, idempotency
│   ├── NoOpRerankerTests.cs              ← Top-K sort by score
│   ├── CrossEncoderRerankingHelpersTests.cs ← Truncation, token-type IDs, logit combination
│   ├── EmbeddingPrefixTests.cs           ← query:/passage: prefix → different vectors
│   └── CorpusFreshnessTrackerTests.cs    ← Staleness threshold, state tracking
│
├── EpdKnowledge.Tests.Integration/       ← 6 classes, ~19 tests, requires Docker
│   ├── Helpers/FakeEmbeddingService.cs   ← Hash-based deterministic embeddings
│   ├── IngestionPipelineTests.cs         ← Full pipeline, idempotent upsert
│   ├── GoldenQueryTests.cs              ← 10 parameterized retrieval quality checks
│   ├── SearchInternalKnowledgeTests.cs   ← Layer/ContentType filters, parameter validation
│   ├── GetTransactionContextTests.cs     ← Deterministic fetch, ordering, cap at 20
│   ├── VerifyBoundaryComplianceTests.cs  ← cross_boundary filter, coverage metrics
│   └── OrphanCleanupTests.cs            ← File deletion → Qdrant point removal
│
└── TestData/
    ├── corpus/
    │   ├── standards/                    ← ITI-18, ITI-43 spec markdown
    │   ├── internal/                     ← community-fhir-isolation, xua-token-validation
    │   └── legal/                        ← rs-816-11
    └── golden-queries.json              ← 10 queries with assertions
```

---

## Test pyramid

| Layer | What to prove | Docker? | Key patterns |
|-------|---------------|---------|-------------|
| **Unit** | Pure logic: chunk boundaries, metadata mapping, hash/ID determinism, filter building, data policy regex, reranker math | No | In-memory, factory methods, `Assert.*` |
| **Integration** | Full pipeline: ingest → search → rerank; MCP tool behavior; orphan cleanup | Yes (Testcontainers) | `FakeEmbeddingService`, ephemeral Qdrant, `IAsyncLifetime` |
| **Golden query** | Retrieval quality regression gate | Yes | Parameterized `[Theory]` from JSON, rank assertions |
| **Manual / eval** | Subjective quality on real queries | Optional | Scripted checklist, human review |

---

## 1. Unit test patterns

### Chunker tests (`MarkdownChunkerTests`)

```csharp
[Fact]
public void Chunk_SplitsOnH2Headings()
{
    var md = "# Title\n## Section A\nContent A\n## Section B\nContent B";
    var chunks = _chunker.Chunk(md, "test.md", Layer.Standard, ContentType.Spec);
    Assert.Equal(2, chunks.Count);
    Assert.Equal("Title > Section A", chunks[0].HeadingPath);
}
```

Key assertions: chunk count matches H2 count, `HeadingPath` is `"DocTitle > H2Heading"`, `ContentHash` is deterministic (SHA-256), empty H2 sections are skipped.

**Planned (5-tier)**: when `SourceTier` parsing is implemented, add tests that:
- Parse `SourceTier: 2` from H2 metadata footer → `ChunkMetadata.SourceTier == 2`
- Missing `SourceTier` line → `ChunkMetadata.SourceTier == null` (backward compatible)
- Invalid `SourceTier: 9` → validation error or default to null

### Validator tests (`ChunkValidatorTests`)

Test that `ChunkValidator.Validate()` catches: missing `SourceFile`, missing `Content`, invalid `Layer` enum, invalid `ContentType` enum, default `IngestedAt`. Each produces a specific error string in `ValidationResult.Errors`.

### Data policy tests (`DataPolicyEnforcerTests`)

6 regex patterns tested: password literals, connection strings, API keys, bearer tokens, Swiss AHV numbers (`756.XXXX.XXXX.XX`), patient IDs. Clean content returns `null` (no violation).

### Reranker helper tests (`CrossEncoderRerankingHelpersTests`)

- **Truncation**: query + passage exceeding 512 tokens → passage truncated first, then query, leaving room for 3 special tokens ([CLS], 2×[SEP])
- **Token-type IDs**: segment A (0) for [CLS]+query+[SEP], segment B (1) for passage+[SEP]
- **Logit combination**: 1 logit → as-is; 2 logits → `[1]-[0]`; N logits → `[^1]`

### Deterministic ID tests (`DeterministicIdTests`)

Same content → same GUID (UUIDv5 from SHA-256). Different content → different GUID. Hash is lowercase hex.

### Embedding prefix tests (`EmbeddingPrefixTests`)

`"query: text"` and `"passage: text"` produce **different** 768-dim vectors, confirming E5 prefix discipline.

---

## 2. Integration test patterns

### FakeEmbeddingService

```csharp
public sealed class FakeEmbeddingService : IOnnxEmbeddingService
{
    public bool IsReady => true;
    // Generates deterministic 768D vectors from text hash
    // Normalized to unit length
    // No ONNX model dependency
}
```

This is the backbone of all integration tests — it makes search results **deterministic** without loading ONNX models.

### Qdrant lifecycle

```csharp
public class MyTests : IAsyncLifetime
{
    private readonly QdrantContainer _container;

    public async Task InitializeAsync()
    {
        _container = new QdrantBuilder().Build();
        await _container.StartAsync();
        // Use _container.Hostname (NOT "localhost") for client
        var client = new QdrantClient(_container.Hostname, _container.GetMappedPublicPort(6334));
        var initializer = new QdrantCollectionInitializer(client);
        await initializer.InitializeAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}
```

**Critical**: use `_container.Hostname`, not `localhost` — Testcontainers may use a different host.

### Ingestion pipeline tests

- **Idempotency**: ingest same corpus twice → point count unchanged (same deterministic IDs)
- **Full flow**: scan → chunk → validate → embed (fake) → upsert → verify in Qdrant

### Orphan cleanup tests

Delete a source file from disk → run pipeline → verify: Qdrant points for that file are removed, points from remaining files are untouched, state tracking entry is removed.

---

## 3. Golden query tests

```json
// golden-queries.json
[
  {
    "id": "GQ-02",
    "query": "XUA token validation in multitenant layer",
    "expectedTransaction": "IUA-token",
    "expectedLayer": "multitenant",
    "minRank": 3,
    "language": "en"
  }
]
```

**10 queries** (5 EN, 5 DE/mixed) parameterized via `[Theory]` + `[MemberData]`. Each asserts that the expected transaction/layer appears in the top N results after search.

**When to update golden queries**: after chunking changes, embedding model changes, or metadata schema changes. Version-control the **expected metadata**, not floating-point scores.

### Tier-aware golden queries (planned)

When `SourceTier` is implemented, extend golden queries with tier assertions:

```json
{
  "id": "GQ-T1",
  "query": "IHE base specification for ITI-57 message structure",
  "expectedTransaction": "ITI-57",
  "expectedSourceTier": 1,
  "minRank": 3
}
```

This validates that tier filtering works: a query about "IHE base spec" returns tier-1 chunks, not tier-2 (CH-EPD) or tier-4 (C# impl). Key test scenarios:

- Query for pure IHE spec → top result is `source_tier: 1`
- Query for Swiss EPD constraints → top result is `source_tier: 2`
- Query for C# implementation → top result is `source_tier: 4`
- Query without tier filter → results span multiple tiers (current behavior preserved)

---

## 4. MCP tool integration tests

| Tool | Tests | Key assertions |
|------|-------|---------------|
| **SearchInternalKnowledge** (5) | Layer filter works, ContentType filter works, invalid layer → error, invalid contentType → error, empty query returns results |
| **GetTransactionContext** (5) | Returns chunks for transaction ID, ordered by ContentType priority (Spec first), capped at 20, invalid layer → error, empty transactionId → error |
| **VerifyBoundaryCompliance** (4) | Returns only `cross_boundary=true` chunks, coverage metrics present, invalid boundary → error, empty transaction → error |

All tools return `ToolErrorResponse { Error, Code: "INVALID_PARAMETER" }` on bad input — test this explicitly.

---

## 5. Test fixtures and data

### Test corpus structure

```
TestData/corpus/
├── standards/
│   ├── iti18-registry-stored-query.md    ← Full H2 sections with metadata
│   └── iti43-retrieve-document.md
├── internal/
│   ├── community-fhir-isolation.md       ← cross_boundary: true content
│   └── xua-token-validation.md           ← multitenant layer content
└── legal/
    └── rs-816-11.md                      ← Layer: law
```

Each file follows the production format: H1 title, multiple H2 sections, metadata footers (`Transaction:`, `Layer:`, `ContentType:`, optional `cross_boundary:`).

### Data hygiene rules

- Store **small markdown snippets** under `TestData/` — no patient data, no secrets
- For golden retrieval, version-control **expected metadata** (transaction, layer), not absolute scores
- ONNX model files are **never committed** — skip ONNX-dependent tests when `models/` is absent

---

## 6. Mock boundaries

| Dependency | Mock approach | Used in |
|------------|---------------|---------|
| ONNX embedding | `FakeEmbeddingService` (hash-based 768D vectors) | All integration tests |
| Qdrant | `Testcontainers.Qdrant` (real ephemeral instance) | Integration tests |
| HTTP (scraping) | `HttpMessageHandler` with canned HTML | Corpus gen tests (future) |
| Anthropic API | `HttpMessageHandler` with canned JSON response | Corpus gen tests (future) |
| File system | Temp directory per test | Ingestion pipeline, orphan cleanup |
| Console output | `IConsole` abstraction or `StringWriter` | CLI output assertions |

---

## 7. Definition of Done (testing) for common story types

| Story type | Minimum tests |
|------------|---------------|
| New MCP tool | Handler unit test + integration test with Testcontainer Qdrant |
| Chunker change | Unit tests on chunk boundaries + update golden queries if ranking changes |
| Schema change | Migration test or re-ingest test; verify old IDs handled |
| Reranker tuning | Order-changing test (relevant candidate rises) + fallback test (error → NoOp) |
| New corpus category | Layer inference test + ingestion integration test with fixture file |
| Data policy rule | Unit test with matching and non-matching content |
| Ops (CronJob) | Dry-run ingestion in CI with fixture folder; exit code 0 |
| **SourceTier addition** | Chunker parses `SourceTier:` lines; Qdrant index created; MCP filter works; golden queries with tier assertions; backward compat (null when missing) |

---

## 8. What not to over-test

- Do not snapshot **entire** Qdrant payloads on every run — too brittle
- Do not require **GPU** for CI; ONNX CPU is enough
- Do not duplicate **IHE spec compliance** in tests — use targeted golden queries; human review remains for nuanced conformance
- Do not test ONNX model loading in standard CI — gate behind `[Trait("Category", "ONNX")]` or `Skip`
- Do not test exact float scores — test **ranking order** and **metadata presence**

---

## Quick checklist before sign-off

- [ ] E5 **query/passage** prefixes covered by tests
- [ ] At least one **end-to-end** ingest → search path in CI (FakeEmbeddingService + Testcontainers)
- [ ] Golden queries updated when chunking or model changes
- [ ] MCP errors are **observable** (ToolErrorResponse with code), not silent empty lists
- [ ] Qdrant tests use `_container.Hostname` (not hardcoded `localhost`)
- [ ] Qdrant tests use **unique collection** or ephemeral container to avoid flakiness
- [ ] Data policy regex patterns have both positive (violation detected) and negative (clean content) tests
- [ ] Reranker fallback behavior tested (exception → vector-score ordering preserved)
- [ ] Orphan cleanup tested (file removed → points deleted → remaining data intact)
- [ ] When `SourceTier` is implemented: chunker parsing, Qdrant index, MCP filter, and tier-aware golden queries all covered
