---
name: code-archaeology
description: >-
  Strategies for reading, extracting, and presenting C# and config excerpts from the
  RAG-EPD / EPD Knowledge RAG codebase. Use when the Code Archaeologist traces type
  chains, computes test vectors, detects stale references, or produces self-contained
  blocks for story refinement (EpdKnowledge.Core, Ingestion, Service, Docs).
---

# Code Archaeology — RAG-EPD Source Extraction

Use this skill when reading files under the **RAG-EPD repository root** (via `additionalDirs`) to produce self-contained excerpts for refined stories.

---

## Extraction Strategy

### 1. Complete member extraction

Never extract partial methods. When a story references a line range, extract the **entire** method, constructor, or record — plus signature and closing braces.

```
BAD:  Lines 40-55 only (body fragment without class context)
GOOD: Full `SearchAsync` method with usings summarized in a comment if needed
```

### 2. Type chain resolution (C#)

When extracting a method, include every type it exposes in its signature and critical locals.

```csharp
// If extracting this method:
public async Task<IReadOnlyList<ScoredChunk>> SearchAsync(SearchFilter filter, CancellationToken ct)

// You MUST also extract (or inline summaries for huge types):
// - SearchFilter, ScoredChunk definitions
// - Any enum used in filters
```

Follow chains up to **2 levels**; beyond that, comment the shape.

### 3. Dependency depth limit

Level 0: the target method  
Level 1: parameter and return types  
Level 2: types nested in those types  
Level 3+: `// ChunkMetadata: see Docs or prior excerpt — fields: Layer, Transaction, …`

---

## RAG-EPD — Key path map (typical)

| Area | Path (from repo root) | Notes |
|------|------------------------|--------|
| Core | `src/EpdKnowledge.Core/` | Models, `OnnxEmbeddingService`, `QdrantSearchService`, shared clients |
| Ingestion | `src/EpdKnowledge.Ingestion/` | `Chunkers/`, `Sources/`, pipeline entry |
| Service | `src/EpdKnowledge.Service/` | MCP tools, `Program.cs`, DI |
| Docs | `Docs/EPD Knowledge RAG.md` | Schema, tool contracts, pipeline |
| Corpus | `corpus/` | Fixture paths for ingestion stories |

If `src/` is not yet populated, use **architecture docs** and state that excerpts are **proposed** from the spec, not read from disk.

---

## Test vector computation

### Static trace

For deterministic logic (hash, filter building, prefix rules):

1. Read the implementation  
2. Apply inputs step by step  
3. Document derivation in the table  

### E5 prefix example

Story mentions embeddings: verify **`query: `** vs **`passage: `** prefixes per model docs — wrong prefix → wrong vectors.

### When static trace fails

Say so explicitly: e.g. ONNX output needs a golden tensor test or running `dotnet test` with a fixture.

---

## Stale reference detection

1. Open the file at the path the story cites  
2. Compare line range and member names  
3. If different, report and supply the current excerpt  

```markdown
#### Stale reference: Story {NN}

- **Story says**: `QdrantSearchService.cs:40` — `SearchAsync`
- **Current**: method renamed or moved — provide current location and code
```

---

## Code excerpt format

Use **csharp** (or **json** for Qdrant payload examples):

```csharp
// Source: src/EpdKnowledge.Core/Models/ChunkMetadata.cs:1-45
// Last verified: current at extraction time

public sealed record ChunkMetadata(
    string Layer,
    string? Transaction,
    bool CrossBoundary,
    // ...
);
```

---

## Common pitfalls

- **Don't assume project layout**: confirm path exists under RAG-EPD root  
- **Don't skip exception types**: if code throws, include or cite the exception type  
- **Don't truncate critical methods**: prefer full method over summary  
- **Don't invent vectors**: if unsure, flag GAPS_FOUND  
