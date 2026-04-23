---
name: rag-epd-architecture
description: >-
  EPD Knowledge RAG technical architecture — .NET 9 solution layout (EpdKnowledge.Core,
  EpdKnowledge.Ingestion, EpdKnowledge.Service), Qdrant vector store with collection
  aliasing and payload indexes, ONNX in-process embedding (multilingual-e5-base 768-dim)
  and optional cross-encoder reranker (ms-marco-MiniLM-L-6-v2), MCP tools over
  StreamableHTTP transport (ModelContextProtocol 1.1.0), ingestion pipeline with
  data-policy enforcement and orphan cleanup, deterministic deduplication via UUIDv5,
  and AKS/Docker deployment with CronJob ingestion.
  Use when designing, reviewing, or changing RAG components, chunking, search/rerank flow,
  MCP tool contracts, corpus governance, or deployment topology for this project.
---

# RAG-EPD — Technical Architecture

Ground analysis in the **EPD Knowledge RAG** system: the `src/` tree, `AGENTS.md`, and `Docs/EPD Knowledge RAG.md`. The RAG stack supports Swiss EPD development — IHE specs, CH-EPD profiles, legal context, and internal knowledge. Not generic .NET tutorials.

---

## Stack overview

| Component | Choice | Version / detail |
|-----------|--------|------------------|
| Runtime | .NET 9.0 | All projects target `net9.0` |
| Vector DB | Qdrant | v1.12.4, REST :6333 + gRPC :6334 |
| Embeddings | `multilingual-e5-base` ONNX | 768 dims, ~1.1 GB, in-process via ONNX Runtime 1.20.x |
| Reranker | `ms-marco-MiniLM-L-6-v2` ONNX | ~80 MB, optional via config flag, CPU, sigmoid scoring |
| MCP host | ModelContextProtocol 1.1.0 | **StreamableHTTP** transport (`WithHttpTransport()`) at `POST /mcp` |
| Tokenizers | Microsoft.ML.Tokenizers 2.0.x | SentencePiece (embeddings), BertTokenizer (reranker) |
| Ingestion | .NET console / K8s CronJob | Batch embed (50), orphan cleanup, data-policy enforcement |

**No external embedding server** — ONNX Runtime runs in-process for both embedding and reranking. ~600 MB RAM with both models loaded.

---

## Solution structure

```
RAG-EPD/
├── docker-compose.yml              ← Qdrant v1.12.4 (ports 6333/6334)
├── models/                          ← .gitignore'd; download via scripts/download-model.ps1
│   ├── multilingual-e5-base/        ← model.onnx + sentencepiece.bpe.model
│   └── reranker/                    ← ms-marco-MiniLM-L-6-v2.onnx + vocab.txt
├── corpus/                          ← Indexed knowledge (currently corpus/standards/ only)
├── src/
│   ├── EpdKnowledge.Core/          ← Shared: models, embedding, search, reranking, infra
│   │   ├── Models/                  ← ChunkMetadata, Enums, ScoredChunk, SearchFilter, ToolResponses
│   │   ├── Embedding/               ← IOnnxEmbeddingService, OnnxEmbeddingService
│   │   ├── Search/                  ← IQdrantSearchService, QdrantSearchService
│   │   ├── Reranking/               ← IRerankerService, OnnxCrossEncoderReranker, NoOpReranker
│   │   └── Infrastructure/          ← DeterministicId, QdrantCollectionInitializer, CorpusFreshnessTracker
│   ├── EpdKnowledge.Ingestion/     ← Console pipeline
│   │   ├── Chunkers/               ← IChunker, MarkdownChunker
│   │   ├── Sources/                ← FolderScanner, StateRepository
│   │   ├── Validation/             ← ChunkValidator, DataPolicyEnforcer
│   │   ├── IngestionPipeline.cs
│   │   └── Program.cs              ← CLI: --ingest <folder> | --trigger-now
│   ├── EpdKnowledge.Service/       ← MCP server (StreamableHTTP)
│   │   ├── Tools/                  ← SearchInternalKnowledgeTool, GetTransactionContextTool, VerifyBoundaryComplianceTool
│   │   └── Program.cs             ← DI, health endpoints, MapMcp("/mcp")
│   └── EpdKnowledge.sln
├── tests/
│   ├── EpdKnowledge.Tests.Unit/    ← 8 test classes, xUnit, no Docker
│   └── EpdKnowledge.Tests.Integration/ ← Testcontainers.Qdrant, FakeEmbeddingService, golden queries
├── k8s/                            ← qdrant-deployment, epdknowledge-deployment, ingestion-cronjob
└── Docs/                           ← Architecture, PoC plan, dispatch pattern, backlog
```

### Project boundaries

| Project | Responsibility | Key interfaces |
|---------|---------------|----------------|
| **Core** | Domain models, ONNX inference, Qdrant client, reranking | `IOnnxEmbeddingService`, `IQdrantSearchService`, `IRerankerService` |
| **Ingestion** | File scan → chunk → validate → embed → upsert | `IChunker`, `DataPolicyEnforcer`, `ChunkValidator`, `StateRepository` |
| **Service** | MCP server, health endpoints, query pipeline | 3 MCP tools, health checks at `/health/*` |

---

## Domain types (stable — serialized to Qdrant)

```csharp
// EpdKnowledge.Core/Models/Enums.cs — all with [JsonConverter(typeof(JsonStringEnumConverter))]
public enum Layer        { Multitenant, Shared, Community, Standard, Law }
public enum ContentType  { Spec, ReferenceImpl, EdgeCase, Decision, Config, Test }
public enum Boundary     { TokenPropagation, ProtocolTranslation, CommunityIsolation }
```

```csharp
// EpdKnowledge.Core/Models/ChunkMetadata.cs
public sealed record ChunkMetadata
{
    public required Layer Layer { get; init; }
    public required ContentType ContentType { get; init; }
    public required string SourceFile { get; init; }
    public required string HeadingPath { get; init; }
    public required string ContentHash { get; init; }
    public required string Title { get; init; }
    public required string Content { get; init; }
    public required DateTimeOffset IngestedAt { get; init; }
    public string? Component { get; init; }
    public string? Transaction { get; init; }
    public bool CrossBoundary { get; init; } = false;
    public int? SourceTier { get; init; }   // ← planned: 5-tier content model (see below)
}
```

### 5-tier content model (planned — see `Docs/corpus-5tier-analysis.md`)

Each H2 section in a corpus file belongs to one of 5 tiers, annotated via a `SourceTier` metadata line in the markdown:

| Tier | Content | `ContentType` typical | Example H2 |
|------|---------|----------------------|------------|
| **1** | IHE TF base standard | `spec` | Overview, Message Structure, ATNA Audit |
| **2** | Swiss CH-EPD / legal context | `spec` | CH-EPD Deprecation Workflow, Authorization (CH-EPD Roles) |
| **3** | Other authoritative sources | `decision` | ehealthsuisse guides, community docs |
| **4** | C# implementation reference | `reference_impl` | C# Client Implementation Pattern |
| **5** | Kotlin implementation reference | `reference_impl` | Kotlin Client Implementation Pattern |

**H2 ordering convention** within a file: Tier 1 first (top), then 2, then 3, then shared implementation reference (SOAP envelopes), then 4, then 5.

**Why this matters for search**: Tier 1 and 2 currently both have `ContentType: spec` and `Layer: standard` — without `SourceTier`, a coding agent cannot distinguish "give me pure IHE spec" from "give me CH-EPD constraints". Adding `source_tier` as a Qdrant payload index enables this filter.

**Implementation requires**:
1. `SourceTier` property on `ChunkMetadata` (nullable int, 1–5)
2. `MarkdownChunker` parses `SourceTier:` metadata lines from H2 sections
3. New `source_tier` keyword index in Qdrant (via `QdrantCollectionInitializer`)
4. MCP tools accept optional `sourceTier` filter parameter
5. Corpus generation system prompt and dispatch workers annotate every H2

---

## Qdrant: collection and metadata

| Setting | Value |
|---------|-------|
| Collection | `epd_knowledge_v1` |
| Alias | `epd_knowledge` (always query the alias) |
| Vectors | 768 dimensions, Cosine distance |
| Point IDs | UUIDv5 from SHA-256(content) via `DeterministicId.FromContent()` |

### Payload indexes

| Field | Index type | Purpose |
|-------|-----------|---------|
| `layer` | Keyword | Filter by architecture layer |
| `component` | Keyword | Filter by component (xua_validator, fhir_facade, ...) |
| `content_type` | Keyword | Filter by spec/reference_impl/edge_case/... |
| `transaction` | Keyword | Filter by IHE transaction ID (ITI-18, ITI-71, ...) |
| `cross_boundary` | Bool | Filter chunks describing cross-layer behavior |
| `source_tier` | Keyword | **Planned**: filter by 5-tier content model (1=IHE base, 2=CH-EPD, 3=other authoritative, 4=C# impl, 5=Kotlin impl) |

### Payload field mapping (snake_case in Qdrant)

```
layer, content_type, source_file, heading_path, content_hash,
title, content, ingested_at, component, transaction, cross_boundary,
source_tier   ← planned
```

---

## ONNX services

### Embedding (`OnnxEmbeddingService`)

- Model: `multilingual-e5-base` (768 dim, max 512 tokens)
- Tokenizer: SentencePiece (`sentencepiece.bpe.model`)
- **E5 prefix rule (critical)**:
  - `"query: "` for search queries → `EmbedQueryAsync()`
  - `"passage: "` for indexed text → `EmbedPassageAsync()`
  - Missing prefixes severely hurt retrieval quality
- Pooling: mean pooling → L2 normalization
- Never call the underlying inference directly — always use the interface methods

### Reranker (`OnnxCrossEncoderReranker`)

- Model: `ms-marco-MiniLM-L-6-v2` (cross-encoder)
- Tokenizer: `BertTokenizer` from `vocab.txt`
- **Optional**: enabled via `Reranking:UseCrossEncoder = true`; disabled → `NoOpReranker` (top-K by vector score)
- Encoding: `[CLS] query [SEP] passage [SEP]` with token-type IDs (segment A=0, segment B=1)
- Truncation: passage first, then query, max 512 tokens total (via `CrossEncoderRerankingHelpers.TruncatePairToMaxLength`)
- Scoring: sigmoid on logit → `1/(1+exp(-logit))`
- Logit extraction: single → as-is; two → `logits[1]-logits[0]`; many → `logits[^1]`
- **Fallback**: on exception, logs warning and returns original vector-score ordering

---

## MCP tools (StreamableHTTP at `POST /mcp`)

All tools use `[McpServerToolType]` + `[McpServerTool]` attributes and return `Task<object>`.

### `SearchInternalKnowledge`

```
Inputs:  query (string, required)
         layer (string, default "all") → multitenant|shared|community|standard|law|all
         contentType (string, default "all") → spec|reference_impl|edge_case|decision|config|test|all
         sourceTier (int?, planned) → 1|2|3|4|5|null — filter by 5-tier content model
Flow:    validate → health check → vector search (topK=10) → rerank (topK=5)
Returns: ToolSuccessResponse<ScoredChunk> or ToolErrorResponse
```

> **Planned**: `sourceTier` filter enables queries like "give me only IHE base spec (tier 1)" vs "give me CH-EPD constraints (tier 2)" vs "give me C# implementation patterns (tier 4)".

### `GetTransactionContext`

```
Inputs:  transactionId (string, required) → e.g. ITI-18, ITI-43, ITI-71
         layer (string, required) → multitenant|shared|community
Flow:    validate → health check → scroll by filter (limit 20) → order by ContentType priority
Returns: ToolSuccessResponse<ChunkMetadata> ordered: Spec → ReferenceImpl → EdgeCase → Decision
```

### `VerifyBoundaryCompliance`

```
Inputs:  boundary (string, required) → token_propagation|protocol_translation|community_isolation
         transaction (string, required) → IHE transaction ID
Flow:    validate → health check → scroll cross_boundary=true + transaction filter (limit 20)
Returns: { boundary, transaction, results[], coverage: { content_types_represented, total_chunks } }
```

All tools return `ToolErrorResponse { Error, Code: "INVALID_PARAMETER" }` on bad input.

### Health endpoints

| Endpoint | Purpose | Response |
|----------|---------|----------|
| `GET /health/live` | Liveness probe | `{ status: "alive" }` |
| `GET /health/ready` | Readiness (ONNX + Qdrant) | `{ status, onnx: bool, qdrant: bool }` (503 if not ready) |
| `GET /health` | Full status with corpus freshness | `{ status, onnx, corpus: { stale, lastIngestedAt, ageHours } }` |

---

## Ingestion pipeline

### Stages

```
FolderScanner (.md/.markdown)
     │
     ▼
InferLayer (path prefix → Layer enum)
     │
     ▼
MarkdownChunker (H1 = title, H2 = chunk boundaries)
     │
     ▼
DataPolicyEnforcer (regex: passwords, API keys, AHV numbers, patient IDs)
     │
     ▼
ChunkValidator (required fields, enum values, non-empty content)
     │
     ▼
OnnxEmbeddingService.EmbedPassageAsync (batch of 50)
     │
     ▼
QdrantSearchService.UpsertBatchAsync (deterministic IDs → idempotent)
     │
     ▼
StateRepository (tracks file → [pointIds] in .ingestion-state.json)
```

### Layer inference from path

```csharp
"standards/" → Layer.Standard
"legal/"     → Layer.Law
"internal/"  → Layer.Shared
(default)    → Layer.Shared
```

> **Planned extension** (see `Docs/corpus-gen-council-dispatch.md`): `IHE/` → Standard, `FHIR/` → Standard, `config/` → Shared

### Orphan cleanup

On each run, `StateRepository.FindOrphans()` detects files tracked in state but missing from disk → deletes their point IDs from Qdrant → removes tracking entries.

### Data policy enforcement

Regex patterns in `DataPolicy:ExclusionPatterns` (appsettings.json): passwords, connection strings, API keys, bearer tokens, Swiss AHV numbers (`756.XXXX.XXXX.XX`), patient IDs. Violations are logged and rejected before embedding.

### Corpus freshness

`CorpusFreshnessTracker` records last ingestion timestamp; `StalenessThresholdHours` (default 48) determines if corpus is stale. Exposed via `/health` endpoint.

---

## Chunking rules

- **H1** (`# `) → sets doc title; does not emit a chunk
- **H2** (`## `) → starts a new chunk boundary; previous H2 section is emitted
- **H3+** → included as content within their parent H2 chunk
- Empty H2 sections (zero content lines) are **skipped**
- `HeadingPath`: `"DocTitle > H2Heading"`
- `ContentHash`: SHA-256 of chunk text content
- Every chunk must be **self-contained** — the model sees only the chunk, not the full document

### Metadata footer per H2

Each H2 section in corpus files ends with metadata lines that the chunker parses:

```markdown
## Swiss EPD Constraints
...content...

Transaction: ITI-57
Layer: standard
ContentType: spec
SourceTier: 2
cross_boundary: true
```

The chunker extracts `Transaction`, `Layer`, `ContentType`, `SourceTier`, and `cross_boundary` from these footer lines and maps them to `ChunkMetadata` fields. Currently `SourceTier` is planned (not yet parsed).

### H2 ordering convention (5-tier model)

Within a single transaction file, H2 sections follow this order:

```
Tier 1 — IHE TF base (Overview, Message Structure, ATNA Audit, Error Handling)
Tier 2 — CH-EPD / Swiss constraints (Deprecation Workflow, Authorization Roles)
Tier 3 — Other authoritative sources (ehealthsuisse guides, community docs)
Shared — Implementation reference (SOAP Envelope, XML examples)
Tier 4 — C# Client Implementation Pattern
Tier 5 — Kotlin Client Implementation Pattern
```

This ordering ensures the most authoritative content appears first. The chunker is order-agnostic (it splits on H2 regardless), but the convention helps with generation quality and HITL review.

### Planned chunker specializations

| Category | Chunker | Strategy |
|----------|---------|----------|
| IHE / FHIR | Markdown (current) | One file per transaction; 5–8 H2 sections ordered by tier |
| Legal | Legal chunker (planned) | One chunk per article group with chapter context |
| Internal | Markdown (current) | Logical topic divisions |
| Config | Config chunker (planned) | Parameter tables, OID mappings |

---

## Configuration

### Service (`appsettings.json`)

```json
{
  "Qdrant": { "Host": "localhost", "Port": 6334 },
  "Onnx": { "ModelDirectory": "../../models/multilingual-e5-base" },
  "Reranking": {
    "UseCrossEncoder": false,
    "OnnxModelPath": "../../models/reranker/ms-marco-MiniLM-L-6-v2.onnx",
    "VocabPath": "../../models/reranker/vocab.txt"
  },
  "Corpus": { "StalenessThresholdHours": 48 }
}
```

### Ingestion (`appsettings.json`)

Adds `DataPolicy:ExclusionPatterns` (regex list) and `StateFilePath` (default `.ingestion-state.json`).

### Environment variable overrides

Double-underscore as section separator:

```
Qdrant__Host, Qdrant__Port, Onnx__ModelDirectory,
Reranking__UseCrossEncoder, Reranking__OnnxModelPath, Reranking__VocabPath
```

---

## Deployment topology

### Local (docker-compose)

- Qdrant container (v1.12.4, ports 6333/6334, `qdrant_data` volume)
- Service runs via `dotnet run` on port 5050 (dev) or 5095 (launchSettings)
- Ingestion runs manually: `dotnet run -- --ingest <corpus-folder>`

### AKS (epd-dev namespace)

| Workload | Image | Resources | Notes |
|----------|-------|-----------|-------|
| Qdrant StatefulSet | `qdrant/qdrant:v1.12.4` | 256–512 Mi, 2Gi PVC | Single replica, gRPC :6334 |
| Service Deployment | `epd-knowledge-service:latest` | 520 Mi, port 5050 | Readiness: `/health/ready`, Liveness: `/health/live` |
| Ingestion CronJob | `epd-knowledge-ingestion:latest` | Daily 02:00, `Forbid` concurrency | `--trigger-now`, 2 retries, shared corpus volume |

**Clients** reach MCP at `http://epd-knowledge-service:5050/mcp` over VPN.

---

## NuGet packages (key versions)

| Package | Version | Project |
|---------|---------|---------|
| Microsoft.ML.OnnxRuntime | 1.20.* | Core |
| Microsoft.ML.Tokenizers | 2.0.* | Core |
| Qdrant.Client | 1.* | Core |
| ModelContextProtocol | 1.1.0 | Service |
| ModelContextProtocol.AspNetCore | 1.1.0 | Service |
| Markdig | 0.37.* | Ingestion |
| YamlDotNet | 15.* | Ingestion |

---

## When to open the full docs

| Need | Read |
|------|------|
| Milestones, corpus priorities, validation queries | `Docs/EPD Knowledge RAG.md` |
| Local PoC phases and setup | `Docs/PoC Plan - Local.md` |
| Dispatch pattern for multi-category corpus generation | `Docs/corpus-gen-council-dispatch.md` |
| Chunking, embedding, MCP conventions | `AGENTS.md` |
| Reranker tuning details | `Docs/reranking-analysis.md` |
| 5-tier content model rationale and H2 mapping | `Docs/corpus-5tier-analysis.md` |
