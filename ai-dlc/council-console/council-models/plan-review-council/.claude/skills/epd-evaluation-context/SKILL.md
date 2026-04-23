# EPD Evaluation Framework — Domain Context

## What is RAG-EPD?

A domain-specific Retrieval-Augmented Generation system for the Swiss Electronic Patient Record (EPD / EPR). It indexes technical standards (IHE transactions), Swiss legal requirements (EPDG, EPDV, EPDV-EDI), FHIR profiles, and internal documentation into a Qdrant vector store, then exposes search via MCP tools.

## The Evaluation Framework Being Planned

Three components that measure RAG quality:

### 1. Enriched Golden Queries (~70-90 queries)
- Each query has **graded expected results** (essential / useful / nice-to-have)
- Categorized by type: single-source, cross-transaction, cross-layer, cross-domain, high-level, implementation, verification
- Mechanical metrics: Recall@K, Weighted Recall@K, Tier Coverage, Normative Order

### 2. LLM-as-Judge (Claude API)
- Evaluates search results on 6 dimensions (1-5 each): Completeness, Normative Hierarchy, Cross-source Coherence, Accessibility, Implementation Guidance, Gap Signal
- 4 rubric profiles: Developer, Implementation, Compliance, PM
- Runs on ~65 queries per evaluation (not all queries — only complex + failing ones)

### 3. Corpus Gap Detector
- **Top-down**: compares Qdrant content against expected-coverage.yaml (transaction x tier matrix)
- **Bottom-up**: aggregates gaps detected by the LLM judge
- Produces prioritized gap report with suggested actions

### Composite Scores (0-100)
Four scores, one per user profile, weighted differently:
- **Developer Score**: Recall (30%) + Tier Coverage (15%) + Completeness (25%) + Coherence (15%) + Gap (15%)
- **Implementation Score**: Recall (25%) + Weighted Recall (15%) + Implementation Guidance (35%) + Completeness (15%) + Gap (10%)
- **Compliance Score**: Normative Order (30%) + Tier Coverage (20%) + Normative Hierarchy (25%) + Gap Signal (10%) + Gap (15%)
- **PM Score**: Recall (20%) + Accessibility (40%) + Completeness (25%) + Coherence (15%)

## Swiss EPD Normative Hierarchy

```
EPDG (Federal Law)
  > EPDV (Federal Ordinance)
    > EPDV-EDI (Departmental Ordinance, Annexes 2-5)
      > CH-EPR National Extensions (ChEpd tier)
        > IHE Base Standards (IheBase tier)
          > Implementation guidance (ImplShared, ImplCsharp, ImplKotlin)
```

When Swiss extensions modify or restrict IHE base behavior, the Swiss version takes precedence.

## Key Domain Types

```csharp
enum Layer        { Multitenant, Shared, Community, Standard, Law }
enum ContentType  { Spec, ReferenceImpl, EdgeCase, Decision, Config, Test }
enum SourceTier   { IheBase, ChEpd, Authoritative, ImplShared, ImplCsharp, ImplKotlin }
```

## Corpus Structure

~66 markdown files across:
- `corpus/IHE/` — IHE transactions (ITI-18, ITI-43, ITI-65, ITI-67, ITI-71, ITI-83, PPQ-3/4/5, CH:MHD-1)
- `corpus/FHIR/` — FHIR R4 profiles (DocumentReference, Patient, AuditEvent)
- `corpus/legal/` — Swiss law (EPDG, EPDV, EPDV-EDI)
- `corpus/config/` — OID mappings, endpoints
- `corpus/internal/` — Architecture docs, STS integration

## Search Pipeline

1. Embed query with E5 `"query: "` prefix → 768-dim vector
2. Qdrant vector search (topK=15, min_score=0.35) with optional metadata filters
3. Cross-encoder reranking (ms-marco-MiniLM-L6-v2) → topK=10
4. Return `IReadOnlyList<ScoredChunk>`

## Known Gaps in Current Corpus

- eCH-0213/0214/0215 (Swiss auth standards) — missing entirely
- FHIR CapabilityStatements and ValueSets — missing
- EPDV-EDI Annex 3 — missing
- Long H2 sections silently truncated at 512 tokens by embedder

## Integration with Autoresearch

The evaluation scores are designed to be the **metric** for autoresearch optimization loops:
- Scope A: tune retrieval params (MinVectorScore, topK) — fast, safe
- Scope B: enrich corpus + improve generation pipeline — medium risk
- Scope C: change chunking strategy — high risk, supervised only
