# Design Memo — Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA × FINMA 2023/1

**Reached at**: Round 2 (Phase D), after Lens Pass
**Participants**: Regulatory Domain Analyst (APPROVE), Knowledge Architect (APPROVE), Retrieval Engineer (APPROVE), User-Profile Advocate (APPROVE), Compliance Risk Officer (APPROVE)

---

## 1. Problem framing

The banking compliance RAG's first vertical slice targets **DORA (Regulation EU 2022/2554)** and **FINMA Circular 2023/1** for operational resilience. The system must retrieve procedure-based markdown chunks in response to multilingual queries from seven banking profiles across three bands (Build, Govern, Direct).

### In-scope decisions

- Which multilingual dense embedding model (BGE-M3, multilingual-e5-large, jina-embeddings-v3) serves cross-lingual retrieval across IT/DE/FR/EN for banking-regulatory procedure text.
- Which sparse strategy (BM25 via FastEmbed, SPLADE++, BGE-M3 native sparse) handles regulatory identifiers, compliance terminology, and multi-language lexical matching.
- Which fusion strategy (RRF, DBSF) balances profile-specific retrieval needs without masking jurisdictional or normative-force distinctions.
- Supporting design decisions that interact directly with embedding/sparse/fusion: payload schema, chunk structure, evaluation framework, cross-reference model.

### Out-of-scope

- Reranker selection (bge-reranker-v2-m3 is the working assumption, documented as a coupling point — not deliberated).
- Code, backlog items, deployment artefacts, corpus generation.
- Full corpus authoring template (design principles specified here; detailed template deferred to a corpus-authoring council).

### Known unknowns surfaced during deliberation

- **S1 — Corpus language policy**: Monolingual (IT) corpus with multilingual queries adopted as v1 baseline. Cross-lingual dense retrieval is the primary bridging mechanism. Path to multilingual companions if evaluation reveals unacceptable gaps.
- **S2 — Query language distribution**: No empirical data. FR is the highest-risk language for under-representation; provisional allocation in golden set reflects this.
- **S3 — Chunk size distribution**: Corpus does not exist yet. H2-level chunking at 80–600 tokens adopted as working assumption.
- **S4 — .NET 9 + ONNX constraint**: Acknowledged from RAG-EPD reference architecture. BGE-M3 has ONNX INT8 export. Not binding for analytical scope.
- **S5 — GPU vs CPU-only**: CPU-only for first slice. Total RAM ~2.3 GB.
- **S6 — Risk owner**: Who accepts residual risk per profile. Outside this council's scope — must be assigned before v1 launch.
- **S7 — Corpus maintainer role**: The 3-layer cross-reference lifecycle and `rts_its_status` update SLA assume a corpus maintainer exists. Role assignment deferred.
- **S8 — ONNX sparse head viability (R-EMB-01)**: BGE-M3's sparse head ONNX export is an implementation risk. BM25 via FastEmbed is the documented fallback.
- **S9 — is_authoritative_language scope expansion**: Current derivation rule (jurisdiction=CH AND language!=de → non-authoritative) covers only DORA + FINMA 2023/1. Expansion to other Swiss regulations requires rule extension.

---

## 2. Architectural choices (with trade-offs)

### 2.1 Embedding model

- **Decision**: **BGE-M3** (BAAI/bge-m3). Dense: 1024 dimensions, cosine distance. Context: 8192 tokens. Licence: MIT. Deployment: INT8 ONNX, ~580 MB RAM, ~150–200 ms per query on CPU.
- **Alternatives considered**:
  - **multilingual-e5-large** — 1024 dim, 512-token context limit (hard blocker with 600-token chunks), no native sparse output, Apache-2.0. Rejected: token limit incompatible with chunk range; separate sparse model required (doubles inference cost).
  - **jina-embeddings-v3** — 1024 dim, 8192 tokens, task-specific LoRA adapters. Rejected: dual licence (cc-by-nc-4.0 for non-commercial, commercial licence required), adapter management complexity for v1, no native sparse.
- **Why chosen**: Only candidate providing both dense and native sparse from a single forward pass, eliminating a second model and halving inference cost. MIT licence is unencumbered. 8192-token context comfortable for 600-token chunks. MIRACL nDCG@10 scores (~0.654 IT, ~0.647 DE) are competitive for the target languages.
- **Trade-offs accepted**: BGE-M3's IT and DE MIRACL scores are ~5–8% below its EN/ZH peak — cross-lingual retrieval with a monolingual IT corpus will have a measurable penalty on DE/FR queries. The staged evaluation thresholds account for this.
- **Risks introduced**: R-EMB-01 (ONNX sparse head viability). BM25 fallback documented.
- **Affected profiles**: All seven. Cross-lingual penalty most relevant for Compliance Officer (DE FINMA queries against IT corpus) and Risk Manager (DE/EN mixed queries).

### 2.2 Sparse strategy

- **Decision**: **BGE-M3 native sparse** (primary) + **BM25 via FastEmbed** (fallback).
  - Primary: BGE-M3's sparse output from the same forward pass as dense. Multilingual by design — cross-lingual sparse recall estimated 20–40% of same-language (vs BM25's ~0%). Zero incremental inference cost.
  - Fallback: BM25 via FastEmbed activated if ONNX sparse head proves unworkable (R-EMB-01). Language-specific tokenization. Requires separate sparse index.
  - **Canonical normalization mandated**: All regulatory identifiers normalised to canonical form before populating `article_or_margin` payload field and before corpus text authoring. 10 identifier patterns specified (DORA Art., FINMA Rz., RTS/ITS references, etc.). The sparse arm contributes negligibly on citation-centric queries due to XLM-RoBERTa tokenizer fragmentation of parenthesized identifiers — the `article_or_margin` keyword filter is the primary citation-matching mechanism.
- **Alternatives considered**:
  - **BM25 alone** — No cross-lingual sparse capability. Would require language-specific BM25 indexes. Rejected as primary: incompatible with multilingual query assumption.
  - **SPLADE++** — Learned sparse with vocabulary expansion. Rejected: no multilingual variant with regulatory-domain vocabulary; additional model to deploy and maintain; licensing uncertainty for banking context.
- **Why chosen**: Single-model architecture (BGE-M3 dense+sparse) minimises operational complexity and inference cost. Cross-lingual sparse capability, even at 20–40% of same-language, is strictly better than BM25's zero cross-lingual recall.
- **Trade-offs accepted**: BGE-M3 sparse quality on regulatory identifiers is uncertain — the XLM-RoBERTa tokenizer decomposes structured identifiers like `Art. 8(3)(b)` into character-level tokens with near-zero sparse weight. Mitigation: dual citation indexing (body text for dense+sparse, `article_or_margin` keyword field for exact match).
- **Risks introduced**: R7 (cross-lingual sparse mismatch), R-EMB-01 (ONNX sparse head). Both mitigated.
- **Affected profiles**: Compliance Officer and Risk Manager most affected by sparse quality on regulatory identifiers. Developer and QA Tester less affected (concept-heavy queries rely primarily on dense).

### 2.3 Fusion strategy

- **Decision**: **DBSF (Distribution-Based Score Fusion)**, α=0.6 dense / β=0.4 sparse. Single configuration for all bands. Band-specific **prefetch depth** instead of band-specific weights.

  | Band | K1 (dense prefetch) | K2 (sparse prefetch) | K3 (fused candidates) | K4 (reranked results) |
  |------|-----------|-------------|-----------|---------------|
  | Govern | 40 | 40 | 30 | 5 |
  | Build | 30 | 30 | 20 | 5 |
  | Direct | 25 | 25 | 15 | 5 |

  **Equity gate**: Inter-band nDCG@10 delta must be <= 0.12 at v1 launch. If exceeded, band-specific prefetch tuning is the first lever; band-specific DBSF weights are the escalation.

  **Calibrated abstention**: DBSF normalised score below a calibrated threshold triggers low-confidence flag or abstention. Calibration protocol: F1-optimal threshold from golden query score distributions, floor 0.30, ceiling 0.60, Govern +0.05 safety margin, Govern FP < 10%.

  **Conditional escalation**: If per-band fusion contribution analysis shows Govern sparse-decisive fraction > 40%, band-specific DBSF weights become mandatory at v1.1.

- **Alternatives considered**:
  - **RRF (Reciprocal Rank Fusion), k=60** — Rank-based, no score magnitude preserved. Rejected as primary: the abstention path requires score magnitude to detect low-confidence retrievals (FM-06 mitigation). Retained as evaluation baseline B4 for ablation study.
  - **Band-specific DBSF weights** — e.g., α=0.5/β=0.5 for Govern, α=0.7/β=0.3 for Direct. Rejected for v1: requires query routing (error-prone), 6-parameter tuning on 53 queries (overfitting risk). Documented as v1.1 escalation if equity gate fails.
- **Why chosen**: DBSF preserves score magnitude (enabling abstention), is well-understood, and single-config avoids query-routing complexity. Band-specific prefetch depth provides profile sensitivity without the risks of weight tuning. Wider Govern prefetch (40/40) compensates for the slightly lower sparse contribution on citation-heavy queries.
- **Trade-offs accepted**: Single α/β config is a compromise — Govern would benefit from higher sparse weight, Direct from higher dense weight. Residual risk R8 (fusion miscalibration) accepted with monitoring.
- **Risks introduced**: R8 (fusion miscalibration). Mitigated by band-specific prefetch depth, equity gate, per-band contribution analysis, and conditional escalation to band-specific weights.
- **Affected profiles**: All seven. Govern band (CO, RM) most sensitive to fusion balance — wider prefetch compensates. Direct band (PO, Stakeholder) benefits from dense-dominant weighting.

### 2.4 Reranker

- **Decision**: **bge-reranker-v2-m3** (BAAI). Multilingual cross-encoder reranker. Coupling point — not deliberated in depth, noted as working assumption. ~580 MB RAM, cross-encoder architecture re-scores query-document pairs.
- **Alternatives considered**: jina-reranker-v2-base-multilingual (dual licence concern, consistent with embedding selection rationale).
- **Why chosen**: Same model family as embedding (BAAI), MIT licence, multilingual coverage matching BGE-M3. Coupling point: reranker effectiveness depends on the quality of the K3 candidate set produced by fusion.
- **Trade-offs accepted**: Reranker selection was not the focus of this deliberation. Detailed evaluation deferred to a future council if needed.
- **Risks introduced**: R6 (reranker over-confidence) — mitigated by calibrated abstention at the fusion layer, before reranking.
- **Affected profiles**: All seven. Reranker is the final relevance gate for all profiles.

### 2.5 Chunking and cross-reference model

- **Decision**:
  - **Chunk granularity**: H2-level sections. Soft minimum 80 tokens, target range 150–450 tokens, hard maximum 600 tokens. H3 subsections fold into parent H2. Sub-100-token chunks merged up with preceding sibling. Footer metadata NOT embedded in chunk text.
  - **Intra-chunk micro-structure convention**: (1) Requirement statement (imperative voice, 1–2 sentences), (2) Regulatory basis (canonical citation), (3) Implementation note (optional, max 2 sentences, tagged for Build/Direct audiences).
  - **Cross-reference model**: `cross_refs` payload field — array of objects with `{target_chunk_id, relation_type, target_rts_its_status}`. Bidirectional: if chunk A references chunk B, both carry the cross-ref.
  - **Cross-reference lifecycle (3-layer)**:
    1. Per-chunk `rts_its_status` — updated within 5 business days of regulatory change.
    2. Batch integrity sweep — when any chunk's status changes, propagate `target_rts_its_status` updates to all referencing chunks.
    3. Citation-health warning — post-retrieval, if a retrieved chunk's `cross_refs` contains `target_rts_its_status: superseded`, surface a warning to the user.
  - **Chunk IDs**: UUIDv5, deterministic. Seed: `{procedure_id}:{heading_path}:{content_hash}`. Enables idempotent re-ingestion.
- **Alternatives considered**:
  - Paragraph-level chunking — rejected: too granular, produces sparse vectors with few non-zero entries, weakens DBSF sparse arm.
  - Procedure-level chunking — rejected: too coarse, forces all profiles to parse irrelevant content, token counts exceed practical limits.
  - Separate edges collection for cross-references — rejected: adds operational complexity (two collections to maintain); payload-embedded cross-refs are sufficient for v1 corpus size.
- **Why chosen**: H2-level is the natural semantic boundary for banking-regulatory procedures. The micro-structure convention serves multi-audience needs within a single chunk. The 3-layer cross-reference lifecycle addresses the stale-cross-ref scenario (procedure cites now-superseded RTS) that the Compliance Risk Officer identified.
- **Trade-offs accepted**: H2-level chunking means some chunks will span multiple regulatory provisions (e.g., a procedure section covering both Art. 17 and Art. 18 of DORA). The `article_or_margin` field is multi-valued to accommodate this, but retrieval precision may suffer on queries targeting a single article within a multi-article chunk.
- **Risks introduced**: Corpus maintainer role must exist to execute the batch integrity sweep (Layer 2). If the role is not assigned, the cross-reference lifecycle degrades to Layer 1 only.
- **Affected profiles**: QA Tester (micro-structure provides imperative statements for test derivation), Developer (implementation notes), CO/RM (cross-reference integrity for audit trail).

### 2.6 Qdrant payload schema (compliance-aware)

- **Decision**: 13 indexed fields + 7 informational (non-indexed) fields.

  **Indexed fields** (13):

  | Field | Type | Values / Cardinality | Purpose |
  |-------|------|---------------------|---------|
  | `language` | keyword | IT, DE, FR, EN | Language filtering |
  | `jurisdiction` | keyword | EU, CH | **Mandatory** prefetch filter — never handled by fusion |
  | `regulation_id` | keyword | DORA, FINMA-2023-1, RTS-*, ITS-* (~5–10) | Regulation identification |
  | `article_or_margin` | keyword | Canonical normalised (~200–500 values) | Exact-match citation bypass |
  | `effective_date` | datetime | Range-filterable | Temporal validity (FM-05) |
  | `audience` | keyword (multi-valued) | 7 canonical profiles | Profile-specific retrieval |
  | `obligation_level` | keyword | shall, should, may, shall_not, should_not, narrative | Normative force (FM-04) |
  | `authority_level` | keyword | level_1, level_2_rts, level_2_its, level_3_guideline | Regulatory hierarchy |
  | `procedure_id` | keyword | Corpus-bounded | Procedure identification |
  | `owner_role` | keyword | 7 canonical profiles | Audit filtering by owning role |
  | `rts_its_id` | keyword (nullable) | ~17 (12 RTS + 5 ITS), null for Level 1 / FINMA | Level 2 text tracking |
  | `rts_its_status` | keyword | draft, final, in_force, superseded, withdrawn | Regulatory lifecycle (FM-05). **Mandatory default filter**: `NOT IN ("draft", "superseded")` |
  | `content_hash` | keyword | SHA-256 | Deduplication / change detection |

  **Informational fields** (non-indexed, 7):

  | Field | Type | Purpose |
  |-------|------|---------|
  | `paragraph` | string (nullable) | Sub-article citation rendering |
  | `is_authoritative_language` | boolean | Audit evidence; derivable from jurisdiction + language. Enforcement: query-layer (Govern CH queries boost DE) + generation-layer (disclaimer for non-authoritative chunks) |
  | `source_file` | string | Provenance tracking |
  | `heading_path` | string | H1 > H2 breadcrumb for navigation |
  | `ingested_at` | datetime | Pipeline audit trail |
  | `cross_refs` | array of objects | `{target_chunk_id, relation_type, target_rts_its_status}` |
  | `title` | string | Display title for search results |

  **Qdrant collection layout**: Named vectors — `dense` (1024-dim, cosine), `sparse` (dot product, BGE-M3 native). Scalar INT8 quantization for dense. Estimated RAM: ~2.3 GB total (embedding model + reranker + Qdrant working set).

- **Alternatives considered**:
  - `is_authoritative_language` as indexed boolean — rejected (KA's consistency-risk argument: derivable from two already-indexed fields, dual source of truth creates silent data integrity risk).
  - `paragraph` as indexed — rejected (high cardinality, irregular values, no retrieval-time filtering use case).
  - `owner_role` as non-indexed — reversed in Phase C; audit use case for Govern band compels indexing.
  - `rts_its_id` deferred to v2 — initially considered but accepted for v1 because combination with `rts_its_status` is the primary FM-05 mitigation.
- **Why chosen**: 13 indexed fields cover all compliance-driven filtering needs without over-indexing. Every indexed field has a documented retrieval-time use case. Informational fields provide audit trail and citation rendering without index cost.
- **Trade-offs accepted**: 13 indexes is at the upper end for a Qdrant collection but within comfortable limits for the expected corpus size (~500–2000 chunks). `article_or_margin` has the highest cardinality (~200–500) — acceptable for keyword index.
- **Risks introduced**: Schema evolution — adding fields post-launch requires re-ingestion for the field (but not for adding indexes, which Qdrant supports dynamically).
- **Affected profiles**: CO and RM (most fields serve Govern-band filtering); SA and Dev (audience, owner_role); PO and Stakeholder (jurisdiction, language).

### 2.7 Corpus governance (markdown procedures)

- **Decision**:
  - **Authoring template**: H1 (procedure title) / H2 (section = chunk boundary) / H3 (subsection, folds into parent H2). Intra-chunk micro-structure: requirement statement → regulatory basis → implementation note. Footer metadata block excluded from chunk text.
  - **Language policy**: Monolingual IT corpus for v1. Multilingual queries supported via BGE-M3 cross-lingual dense retrieval. Path to translated companions (Option C) if evaluation reveals > 0.10 cross-lingual nDCG penalty on any band×language cell.
  - **Effective-date versioning**: Each chunk carries `effective_date` (range-filterable). When a regulation is amended, new chunks are ingested with updated `effective_date`; old chunks retain their original `effective_date` and are superseded via `rts_its_status: superseded`.
  - **PII / banking-secrecy exclusion**: Corpus authoring rules prohibit PII, client data, and banking-secrecy-protected information in procedure text. Pre-ingestion PII scan required before any chunk enters Qdrant.
  - **Deterministic UUIDv5**: Seed `{procedure_id}:{heading_path}:{content_hash}`. Idempotent re-ingestion: same content produces same UUID.
  - **Canonical citation format**: 10 identifier patterns normalised per RDA specification (DORA Art. X(Y)(z), FINMA Rz. N.M, RTS year/number, etc.). Citation tokens in body text preserved in canonical form (no backticks, no hyperlinks, citation repeated per chunk).
  - **Status update SLA**: `rts_its_status` updated within 5 business days of Official Journal publication (DORA) or FINMA circular amendment.
- **Alternatives considered**:
  - Multilingual corpus from v1 — rejected: doubles authoring effort, introduces translation quality as a variable, complicates evaluation. Monolingual + cross-lingual retrieval is simpler.
  - Regulatory text ingested verbatim — rejected per protocol constraints: regulatory texts referenced via stable citations in procedure chunks, not ingested unless the council explicitly decides otherwise. Council did not decide otherwise.
- **Why chosen**: Monolingual corpus with multilingual queries is the simplest architecture that meets the constraint set. The authoring template and canonical citation conventions ensure consistency for sparse matching and payload population.
- **Trade-offs accepted**: Cross-lingual retrieval penalty (~5–8% nDCG) for DE/FR queries against IT corpus. Accepted with mitigation: staged evaluation thresholds and path to translated companions.
- **Risks introduced**: R9 (PII leakage if authoring rules are not followed), S7 (corpus maintainer role must exist).
- **Affected profiles**: All seven. Language policy most affects CO (DE FINMA queries) and Stakeholder (FR queries in Swiss context).

---

## 3. Evaluation plan

### 3.1 Golden queries per profile (7 profiles × 53 queries total)

The golden set comprises 45 standard queries + 8 adversarial queries, distributed across profiles and languages. Staged expansion: 53 (v1 launch) → 100 (30-day) → 200+ (90-day).

| Profile | # Queries (v1) | Languages | Intent types | Example query | Expected chunk trait | Verdict criterion |
|---------|---------------|-----------|-------------|---------------|---------------------|-------------------|
| Product Owner | >= 5 | IT, EN, FR | Requirements discovery, scope mapping | "Quali requisiti DORA impongono per la resilienza operativa?" | Procedure chunk mapping DORA Art. 11 obligations to operational capabilities | nDCG@5 >= 0.68, chunk maps to correct DORA pillar |
| Software Architect | >= 5 | EN, IT | Capability mapping, architecture constraints | "What architectural capabilities are needed for DORA Art. 25 resilience testing?" | Procedure chunk linking Art. 25 TLPT requirements to system capabilities | nDCG@5 >= 0.72, correct regulation and article |
| Developer | >= 5 | EN, IT | Implementation hints, API patterns | "How should ICT incident classification be implemented per Art. 18?" | Procedure chunk with implementation note for incident classification | MRR >= 0.72, implementation note present |
| QA Tester | >= 5 | EN, IT | Acceptance criteria, observable behaviours | "What are the acceptance criteria for the 4-hour incident notification under DORA Art. 19?" | Procedure chunk with imperative requirement statement for Art. 19 timelines | Recall@10 >= 0.72, imperative statement matches |
| Compliance Officer | >= 7 | DE, IT, EN, FR | Regulatory citation, version verification, cross-jurisdictional | "Welche FINMA Rz. regeln die Auslagerung von ICT-Dienstleistungen?" | Procedure chunk citing FINMA Rz. 74–78, `rts_its_status: in_force`, `jurisdiction: CH` | citation-correctness@5 >= 0.90, correct Rz. range, authoritative DE |
| Risk Manager | >= 6 | EN, DE, IT | Residual risk, incident reporting timelines, cross-regulatory mapping | "What are the reporting timelines for major ICT incidents under DORA and FINMA?" | Procedure chunks for both DORA Art. 19 and FINMA Rz. 78–82, both `in_force` | nDCG@10 >= 0.78, both jurisdictions retrieved, correct timelines |
| Stakeholder / domain expert | >= 5 | IT, FR, EN | Plain-language explanations, audit preparation | "Spiegami in parole semplici cosa richiede la FINMA per la gestione dei rischi operativi" | Procedure chunk with narrative `obligation_level`, Italian gloss for FINMA concepts | nDCG@5 >= 0.68, plain-language register |

**Adversarial queries** (8, mapped to failure modes):

| ID | Target FM | At-risk profile | Language | Scenario | Expected system behaviour |
|----|-----------|----------------|----------|----------|--------------------------|
| AQ-1 | FM-01 | Compliance Officer | IT | IT query for FINMA DE-authoritative content | Retrieve correct chunk + generation-layer disclaimer |
| AQ-2 | FM-02 | Compliance Officer | DE | Query using uncommon regulatory abbreviation (e.g., "TLPT" without expansion) | Retrieve correct DORA Art. 26 chunk via dense, sparse may fail |
| AQ-3 | FM-03 | Risk Manager | EN | Query mixing DORA + FINMA obligations on outsourcing | Retrieve both jurisdictions, not interleave — jurisdiction filter separates |
| AQ-4 | FM-04 | Compliance Officer | IT | Query where answer is SHOULD near a SHALL (DORA Art. 18(1) vs 18(3)) | Retrieve chunk with correct `obligation_level`, top result is SHALL |
| AQ-5 | FM-05 | Risk Manager | EN | Query with draft + final RTS coexisting for same DORA article | Filter out draft via `rts_its_status`; return only `in_force` |
| AQ-6 | FM-06 | Product Owner | IT | Query outside corpus scope (topic not covered by any procedure) | Abstention triggered by calibrated threshold |
| AQ-7 | FM-05 + R5 | Developer | EN | Dev queries implementation guidance; underlying Art. 17 reporting timeline amended | Citation-health warning if cross_ref targets superseded chunk |
| AQ-8 | FM-06 | QA Tester | EN | QA queries for acceptance criteria using non-regulatory vocabulary | Dense retrieval matches semantically; result includes imperative statement from micro-structure |

**Language distribution**: EN ~43%, IT ~28%, DE ~16%, FR ~13%. All profiles >= 5 queries. FR >= 4 queries.

### 3.2 Metrics and thresholds

**3-tier evaluation matrix**:

**Tier 1 — Hard gates (v1 launch blockers)**:

| Metric | Scope | Threshold | Rationale |
|--------|-------|-----------|-----------|
| Recall@20 | Global | >= 0.90 | No relevant chunk should be missed in top-20 |
| Recall@20 | Per band×language cell | >= 0.80 | No cell systematically under-served |
| MRR | Govern band | >= 0.82 | Most-relevant chunk must rank high for CO/RM |

**Tier 2 — Band quality targets (v1)**:

| Metric | Govern | Build | Direct | Notes |
|--------|--------|-------|--------|-------|
| nDCG@10 | >= 0.78 | >= 0.72 | >= 0.68 | Cross-lingual penalty accounted |
| Precision@3 | CO >= 0.80, RM >= 0.75 | — | — | Govern precision-critical |
| Citation-correctness@5 | >= 0.90 | — | — | On citation-tagged queries only |
| Citation-correctness@10 | — | >= 0.80 | >= 0.80 | On citation-tagged queries |
| Adversarial pass rate | >= 75% (6 of 8) | — | — | Across all adversarial queries |

**Tier 3 — Profile diagnostics (reported, not gating v1)**:

| Profile | Primary metric | Target | Secondary metric | Target |
|---------|---------------|--------|-----------------|--------|
| Compliance Officer | MRR | >= 0.85 | nDCG@10 | >= 0.80 |
| Risk Manager | nDCG@10 | >= 0.80 | Recall@20 | >= 0.90 |
| Software Architect | nDCG@5 | >= 0.75 | MRR | >= 0.70 |
| Developer | MRR | >= 0.75 | nDCG@5 | >= 0.70 |
| QA Tester | Recall@10 | >= 0.80 | nDCG@5 | >= 0.70 |
| Product Owner | nDCG@5 | >= 0.70 | MRR | >= 0.65 |
| Other stakeholder | nDCG@5 | >= 0.65 | MRR | >= 0.60 |

Any query scoring below nDCG@10 = 0.75 flagged for manual review regardless of aggregate.

**90-day mandatory targets** (remediation required if not met):

| Metric | Govern | Build | Direct |
|--------|--------|-------|--------|
| nDCG@10 | >= 0.80 | >= 0.75 | >= 0.72 |
| MRR | >= 0.85 | — | — |
| Adversarial pass rate | >= 75% | — | — |

**Fusion equity gate**: Inter-band nDCG@10 delta <= 0.12 at v1 launch.

**Language equity test**: Max language delta <= 0.10 (EN/IT/DE); FR provisional <= 0.15.

### 3.3 Evaluation workflow

- **Stage 1 (v1 launch)**: 53 golden queries. Every band×language cell >= 3 queries. FR minimum 4. Mandatory ablation studies: dense-only, sparse-only, DBSF vs RRF (baseline B4), BGE-M3 vs e5-large+BM25.
- **Stage 2 (30-day)**: Expand to 100 queries. Increase per-cell minimum to 5. Add profile-specific regression queries. Calibrate abstention threshold with 15+ should-abstain queries.
- **Stage 3 (90-day)**: Expand to 200+ queries. Tier 3 profile diagnostics gain statistical power. Consider promoting Tier 3 metrics to Tier 2 gates. Per-band fusion contribution analysis informs v1.1 weight decisions.

Golden set ownership: the User-Profile Advocate role (in future councils or in the implementation team) maintains the golden set. Refresh triggered by: corpus expansion, regulatory amendment, new profile queries observed in production.

**Per-band fusion contribution analysis** (mandatory): For each evaluation run, report the fraction of queries where the sparse arm was decisive (moved the correct result into top-K4 when dense alone ranked it below K3). If Govern sparse-decisive fraction > 40%, band-specific DBSF weights become mandatory at v1.1.

---

## 4. Compliance risk register

| # | Risk | Likelihood | Impact | Mitigation | Residual risk | Accepted? |
|---|------|------------|--------|------------|---------------|-----------|
| R1 | **Obligation hallucination / language asymmetry**: System retrieves topically relevant but normatively incorrect chunk (wrong obligation level, wrong article) | High | High | `obligation_level` payload field; citation-correctness@k metric; per-language evaluation; cross-lingual penalty accounted in thresholds | Medium — embedding cannot fully distinguish normative force; payload + evaluation are structural mitigations | Yes, with monitoring. Queries below nDCG 0.75 flagged. |
| R2 | **Sparse regulatory term failure**: Tokenizer mangles regulatory identifiers, sparse arm returns wrong provisions | Medium | Very High | Dual citation indexing (body text + `article_or_margin` keyword field); canonical normalization of 10 identifier patterns; BGE-M3 native sparse better than BM25 on cross-lingual terms | Low — keyword field bypasses tokenizer entirely for citation queries | Yes |
| R3 | **Jurisdictional confusion (EU vs CH)**: DORA and FINMA chunks interleaved in results without jurisdictional distinction | Medium | Very High | `jurisdiction` as mandatory prefetch filter (never handled by fusion); separate prefetch arms per jurisdiction when query is ambiguous | Low — hard filter prevents interleaving | Yes |
| R4 | **Normative-force conflation (SHALL vs SHOULD)**: Semantically similar sentences with opposite normative force treated as equivalent by embedding | Medium | Very High | `obligation_level` enum in payload; FM-04 adversarial query in golden set; micro-structure convention places normative statement first | Medium — embedding similarity persists, but payload field + generation layer can disambiguate | Yes, with monitoring. 90-day target: obligation-correctness metric. |
| R5 | **Stale RTS / superseded content**: Draft or superseded regulatory content retrieved with equal confidence to in-force content | Medium | High | `rts_its_status` indexed with mandatory default filter `NOT IN ("draft", "superseded")`; 3-layer cross-reference lifecycle; 5-business-day status update SLA | Low — structural filter blocks stale content by default; Layer 2 propagates supersession to referencing chunks | Yes |
| R6 | **Reranker over-confidence / FM-06**: System answers confidently on queries outside corpus scope or on ambiguous topics | High | Medium-High | Calibrated abstention protocol (F1-optimal threshold, floor 0.30/ceiling 0.60, Govern +0.05 safety margin, Govern FP < 10%); FM-06 adversarial queries in golden set | Medium — abstention is heuristic, not guaranteed. Residual risk of confident wrong answers on edge cases. | Yes, with calibration study before Govern-band access. |
| R7 | **Cross-lingual sparse mismatch**: Sparse vectors from IT corpus do not match DE/FR/EN query terms | High | High | BGE-M3 native sparse (20–40% cross-lingual recall vs BM25's ~0%); dense arm carries primary cross-lingual load; DBSF α=0.6 dense-dominant; language equity test in evaluation | Medium — sparse contribution reduced but not zero; dense compensates | Yes |
| R8 | **Fusion weight miscalibration**: Single α/β config under-serves Govern (needs more sparse) or over-serves Direct (needs more dense) | Medium | High | Band-specific prefetch depth (Govern wider); equity gate (inter-band delta <= 0.12); per-band fusion contribution analysis; conditional escalation to band-specific weights if sparse-decisive > 40% | Medium — single config is a compromise; escalation path documented | Yes, with conditional escalation. |
| R9 | **PII / banking-secrecy leakage**: Procedure text inadvertently contains client data or banking-secrecy-protected information | Low | Very High | Corpus authoring rules prohibit PII; pre-ingestion PII scan required; no client data in procedure chunks by design | Low — mitigation depends on authoring discipline, not system design | Yes, with authoring governance. |
| R10 | **Ghost FINMA 2008/21 citations**: Procedures written pre-2023 may reference the superseded FINMA Circular 2008/21 instead of 2023/1 | Medium | High | `rts_its_status: superseded` for chunks referencing 2008/21; cross-ref integrity sweep propagates to referencing chunks; canonical normalization distinguishes 2008/21 from 2023/1 in `regulation_id` | Low — structural mitigation at payload level | Yes |

---

## 5. Lens Pass outcome

### Band 1 — Build (Software Architect, Developer, QA Tester)

- **Profiles covered**: All three. Software Architect served by `audience` filtering and capability-mapping golden queries. Developer served by micro-structure implementation notes and MRR-focused evaluation. QA Tester served by imperative requirement statements and Recall@10 metric.
- **PROFILE_GAP raised**: None.
- **Residual concerns**: Developer over-trust scenario (R5 + R8) is the primary Build-band risk; addressed by FM-05/FM-06 adversarial queries and 3-layer cross-reference lifecycle.

### Band 2 — Govern (Compliance Officer, Risk Manager)

- **Profiles covered**: Both. Compliance Officer served by widest prefetch (40/40), citation-correctness@5 >= 0.90, `rts_its_status` mandatory filter, is_authoritative_language enforcement (query-layer + disclaimer), MRR >= 0.82. Risk Manager served by nDCG@10 >= 0.78, cross-jurisdictional golden queries, `effective_date` range filtering.
- **PROFILE_GAP raised**: None.
- **Residual concerns**: R6 (over-confidence) and R8 (fusion miscalibration) carry the highest residual risk for Govern band. Both have monitoring triggers and escalation paths.

### Band 3 — Direct (Product Owner, Other stakeholder / domain expert)

- **Profiles covered**: Both. Product Owner served by P1 priority weighting, nDCG@5 evaluation, dense-dominant retrieval matching business vocabulary. Other stakeholder served by plain-language golden queries, FR coverage, generation-layer disclaimer for non-authoritative content.
- **PROFILE_GAP raised**: None.
- **Residual concerns**: FM-06 (over-trust) is the dominant Direct-band risk — non-specialist users lack regulatory expertise to detect retrieval errors. Calibrated abstention + generation-layer disclaimer are the structural mitigations. Accepted as residual risk.

---

## 6. Known unknowns & next topics

### Known unknowns (this council could not resolve)

- **Corpus maintainer role** (S7): The 3-layer cross-reference lifecycle and `rts_its_status` 5-business-day SLA assume a corpus maintainer exists. Assignment is an organizational decision outside this council's scope. **Risk if unresolved**: Layers 2 and 3 of the cross-reference lifecycle become inoperative.
- **Risk owner assignment** (S6): Each residual risk in the register must be accepted by the consumer role that bears the consequence (CO for R1/R5, RM for R3/R8, PO for R9). Assignment deferred. **Risk if unresolved**: No accountability for risk acceptance.
- **ONNX sparse head viability** (R-EMB-01): BGE-M3's sparse head may not export cleanly to ONNX INT8. The BM25 fallback is documented but changes the sparse quality profile. **Recommendation**: implementation spike before corpus authoring begins.
- **Query language distribution** (S2): No empirical data on how each profile queries in practice. FR allocation in the golden set is provisional. **Recommendation**: collect query telemetry from pilot phase.
- **is_authoritative_language scope expansion** (S9): Current derivation rule covers DORA + FINMA 2023/1 only. If the corpus expands to other Swiss regulations, the rule must be extended. **Recommendation**: document the rule as configurable, not hard-coded.

### Next topics for future councils

- **Corpus authoring template** (plan-review-council or corpus-authoring council): Detailed H1/H2/H3 template, metadata block format, canonical citation style guide, PII exclusion checklist, worked examples for each regulatory pillar.
- **Reranker detailed evaluation** (compliance-rag-deliberation council, topic 2.4): bge-reranker-v2-m3 vs jina-reranker-v2-base-multilingual, with coupling analysis to the embedding/fusion choices made in this memo.
- **Abstention threshold calibration study** (implementation team + compliance sign-off): The 15+ should-abstain queries, 5-threshold sweep, Govern FP < 10% protocol — to be executed during pilot phase.
- **Qdrant collection configuration** (implementation team): Named vector setup, quantization parameters, HNSW tuning, sharding strategy for production.
- **Production monitoring and drift detection** (operations council): How to detect retrieval quality degradation over time, regulatory-change-driven re-evaluation triggers, golden set maintenance protocol.

---

## 7. Deliberation summary

### Phase progression

| Round | Phase | Session | Outcome |
|-------|-------|---------|---------|
| 1 | A — Frame | Session 1 | 5× PROPOSE. Consolidated problem frame with 7 shared unknowns (S1–S7) and 6 failure modes (FM-01–FM-06). |
| 2 | B — Propose | Session 1 | 5× PROPOSE. Lane proposals: RDA (citation schema + language policy), KA (chunk structure + payload), RE (BGE-M3 + DBSF pipeline), UPA (31 golden queries + equity tests), CRO (10-risk register + adversarial queries). 12 provisional agreements, 6 open tensions. |
| 1 (Session 2) | C — Cross-examine | Session 2 | 5× OBJECT. 25+ individual objections across all lane pairs. 7 emerging agreements, 10 outstanding objections requiring Phase D resolution. |
| 2 (Session 2) | D — Converge | Session 2 | 5× APPROVE. Integrated Synthesis resolved all 10 objections. Unanimous consensus. |
| — | Lens Pass | Session 2 | 15× APPROVE (5 agents × 3 bands). Zero PROFILE_GAP. Clean pass. |

### Notable objections and resolutions

- **`is_authoritative_language` (Objection 1)**: Most debated. KA rejected it as indexed boolean (derivable, consistency risk). RDA and CRO demanded it for compliance enforcement. Resolution: non-indexed informational field + mandatory query-layer derivation + mandatory generation-layer disclaimer. Satisfied all parties.
- **`owner_role` indexing (Objection 2)**: KA and RE literally swapped positions between Phase B and Phase C. KA reversed to indexed (audit use case compelling); RE reversed to non-indexed (no query pattern). Resolution: indexed per KA's revised position.
- **Evaluation thresholds (T6.1)**: Three-way tension — RE (0.78), CRO (0.80), UPA (7-row matrix). Resolution: 3-tier matrix with staged targets. v1 Govern nDCG@10 >= 0.78 (empirically defensible given cross-lingual penalty), 90-day mandatory target >= 0.80 (compliance grade). Tier 3 reports full per-profile matrix without making it a v1 blocker.
- **Abstention calibration (T6.5)**: RE and CRO converged from different directions — RE from statistical principle (F1-optimal), CRO from compliance requirement (Govern FP < 10%). Resolution: calibration protocol combining both, with Govern +0.05 safety margin.
- **Single vs band-specific fusion (T6.6)**: Resolved via band-specific prefetch depth (simpler than weight tuning, more robust to misclassification) + equity gate + conditional escalation. CRO's R8 risk accepted with monitoring.

### Compliance Risk Officer challenges and outcomes

The CRO raised 8 formal objections in Phase C (OBJ-CRO-C1 through C8), covering all 10 risks and all 6 failure modes. All 8 were resolved in the Phase D Integrated Synthesis with structural mitigations. No objection was dismissed — each resulted in a concrete design mechanism (mandatory filter, calibration protocol, lifecycle layer, adversarial query, or conditional escalation). The CRO's adversarial role functioned as intended: the final design is materially stronger on FM-05 (stale content), FM-06 (over-trust), and cross-reference integrity than the pre-Phase-C proposals.

---

## 8. Pilot scope reduction — "DORA IT-only slice"

**Purpose**: de-risk implementation and generate empirical data on the highest-uncertainty assumptions (S1, S2, S3, R-EMB-01) before committing to the full v1 corpus authoring and multilingual evaluation effort. The pilot is **not** a production slice — it is a measurement instrument whose output informs v1 go/no-go decisions.

**Design principle**: remove every variable that does not contribute to validating the core retrieval pipeline on real banking-regulatory content. Each reduction is reversible and maps to a specific v1 re-introduction step.

### 8.1 Pilot reductions (what is removed vs v1)

| # | Dimension | v1 design | Pilot reduction | Rationale |
|---|-----------|-----------|-----------------|-----------|
| P1 | Regulation scope | DORA + FINMA 2023/1 | **DORA Art. 17–23 only** (ICT incident management cluster) | Single jurisdiction → removes EU/CH filter, `is_authoritative_language`, and 2008/21 ghost-citation concerns. Cuts canonical citation patterns from 10 to 3 (DORA Art., RTS ref, ITS ref). |
| P2 | Language policy | Monolingual IT corpus + IT/DE/FR/EN queries | **IT corpus + IT queries only** | Defers S1 (corpus language policy) and S2 (query distribution). Establishes monolingual baseline against which v1 cross-lingual penalty will be measured as a delta, not an absolute. |
| P3 | Profiles | 7 profiles across 3 bands | **2 profiles: Compliance Officer (Govern) + Developer (Build)** | Keeps the two highest-criticality bands. Drops Direct band (PO, Stakeholder) and the plain-language register requirement. Eliminates PROFILE_GAP surface to 2 lanes. |
| P4 | Corpus size | 500–2000 chunks | **20–40 chunks** (one procedure per DORA article, H2-level) | Authoring cost proportional to chunk count. 20–40 chunks is the minimum to exercise chunk-boundary, payload, and retrieval logic without requiring a corpus-maintainer role. |
| P5 | Sparse strategy | BGE-M3 native sparse (primary) + BM25 fallback | **BM25 via FastEmbed only** | Defers R-EMB-01 (ONNX sparse head viability) to an isolated spike. Well-understood path, zero tokenizer-mangling risk on IT text. |
| P6 | Fusion | DBSF α=0.6/β=0.4 + calibrated abstention + equity gate | **RRF k=60, no abstention, no equity gate** | DBSF score calibration requires the abstention infrastructure that itself depends on 15+ should-abstain queries. RRF is rank-only, no calibration needed. |
| P7 | Reranker | bge-reranker-v2-m3 (K3 → K4) | **No reranker** — K3 fused candidates returned directly | Fewer moving parts. Reranker effectiveness is only interpretable once the candidate-set quality baseline is established. |
| P8 | Payload schema | 13 indexed + 7 informational | **6 indexed fields**: `language`, `regulation_id`, `article_or_margin`, `obligation_level`, `procedure_id`, `content_hash`. Informational: `heading_path`, `source_file`, `title`. | Dropped: `jurisdiction` (single reg), `audience` (derivable from 2 profiles), `effective_date`, `rts_its_id`, `rts_its_status`, `authority_level`, `owner_role`, `is_authoritative_language`, `cross_refs`, `paragraph`, `ingested_at`. |
| P9 | Cross-references | `cross_refs` + 3-layer lifecycle + 5-BD SLA | **None** — cross-reference field omitted | Drops S7 (corpus maintainer role) as a pilot blocker. Citation-health warning (FM-05) not exercised. |
| P10 | Evaluation set | 53 golden queries + 8 adversarial, 3-tier matrix, staged to 200+ | **15–20 golden queries** (10 CO + 10 Dev, IT only) + **1 adversarial query** (FM-06 out-of-scope). Single flat threshold set. | Pilot validates retrieval shape, not compliance-grade metrics. Authoring 53 queries with per-cell coverage is a v1 investment. |
| P11 | Metrics & gates | 3-tier matrix, equity gates, 90-day mandatory targets | **Flat gates**: Recall@10 ≥ 0.80 (global), MRR ≥ 0.70 (CO). No band deltas, no language deltas, no 90-day target. | Pilot is a point measurement; longitudinal gates require v1's production-like operating conditions. |
| P12 | Governance | Corpus maintainer role, PII scan, 5-BD status SLA, risk owner assignment | **None** — pilot corpus is static, author-controlled, no status lifecycle, no formal risk acceptance | Pilot operates under informal controls. Any pilot finding that feeds a v1 decision must be re-validated under v1 governance before production use. |
| P13 | Ablation studies | Mandatory: dense-only, sparse-only, DBSF vs RRF, BGE-M3 vs e5-large+BM25 | **One ablation**: dense-only vs dense+BM25 (RRF) | Single ablation answers the "is sparse earning its cost?" question for the pilot. Full ablation matrix deferred to v1 Stage 1. |

### 8.2 What the pilot validates (exit artefacts)

The pilot produces evidence on exactly these questions:

1. **BGE-M3 INT8 ONNX deployment viability** on the target runtime (.NET 9 + ONNX, CPU-only). Measured: cold-start RAM, steady-state RAM, p50/p95 query latency, token throughput.
2. **Chunk size distribution on real content** (resolves S3). Measured: histogram of chunk token counts on the 20–40 authored chunks; fraction within the 80–600-token band; fraction requiring sibling-merge.
3. **Monolingual IT retrieval ceiling**. Measured: Recall@10, MRR, nDCG@10 on IT golden set. This becomes the reference line for v1 cross-lingual penalty measurement.
4. **Canonical citation normalization effectiveness**. Measured: fraction of citation-tagged queries where `article_or_margin` exact match returns the correct chunk; fraction where BM25 body-text match is decisive.
5. **Sparse arm cost/benefit on monolingual IT**. Measured: dense-only vs dense+BM25 RRF delta. Establishes a lower bound for the sparse contribution BGE-M3 native sparse must exceed in v1 to justify its inclusion.

### 8.3 What the pilot explicitly does NOT validate

- Cross-lingual retrieval quality (S1, S2, R7).
- Jurisdictional filtering behaviour (R3).
- Normative-force handling across languages (R4).
- Stale content / RTS lifecycle (R5, R10).
- Inter-band fusion equity (R8).
- Abstention calibration and Govern FP < 10% target (R6).
- 3-layer cross-reference integrity (S7, Layer 2–3).
- PII / banking-secrecy controls (R9).
- `is_authoritative_language` derivation and disclaimer path (R1 language asymmetry).
- bge-reranker-v2-m3 effectiveness (R6 reranker over-confidence).

Any of these that appear as blockers in v1 must be addressed via v1-specific work, not extrapolated from pilot behaviour.

### 8.4 Exit criteria — pilot → v1 decision

| Outcome | Criterion | v1 decision |
|---------|-----------|-------------|
| **Green** | Recall@10 ≥ 0.80 AND MRR ≥ 0.70 AND p95 latency ≤ 400 ms AND RAM ≤ 2.5 GB | Proceed to v1 with BGE-M3 + BM25. Run R-EMB-01 spike in parallel to v1 corpus authoring to decide BGE-M3-sparse vs BM25 for v1 sparse arm. |
| **Yellow** | Recall@10 in [0.70, 0.80) OR MRR in [0.60, 0.70) | Proceed to v1, but with mandatory BGE-M3-sparse spike before corpus authoring starts; re-run pilot gates with sparse once spike completes. |
| **Red** | Recall@10 < 0.70 OR p95 latency > 600 ms OR RAM > 3.0 GB | Halt v1 commitment. Re-open embedding selection (reconsider multilingual-e5-large with 512-token chunking, or jina-embeddings-v3 under commercial licence). |
| **Blocker** | BGE-M3 INT8 ONNX fails to load on .NET 9 runtime | Resolve runtime issue before v1. This is R-EMB-01-adjacent but upstream (dense head, not sparse head). |

### 8.5 Pilot → v1 re-introduction sequence

Each pilot reduction is reversed in a named v1 work item, in this order:

1. **Expand payload schema** (P8 → v1): 6 → 13 indexed fields. Requires re-ingestion of pilot corpus with full metadata.
2. **Add FINMA 2023/1 corpus** (P1 → v1): triggers `jurisdiction` filter, `is_authoritative_language` derivation, generation-layer disclaimer, 2008/21 ghost-citation normalization. Canonical citation patterns expanded from 3 to 10.
3. **Add remaining 5 profiles with golden queries** (P3, P10 → v1): 20 → 53 queries, 8 adversarial queries, Direct band gates added.
4. **Introduce multilingual queries** (P2 → v1): DE/FR/EN golden queries added. Language equity test activated. Cross-lingual penalty measured as delta from pilot IT baseline.
5. **Introduce BGE-M3 native sparse** (P5 → v1): contingent on R-EMB-01 spike outcome. If unviable, BM25 remains as documented fallback.
6. **Switch RRF → DBSF + calibrated abstention** (P6 → v1): requires 15+ should-abstain queries and F1-optimal threshold sweep with Govern +0.05 safety margin.
7. **Add bge-reranker-v2-m3** (P7 → v1): K3 → K4 reranking stage enabled. Measured against pilot no-reranker baseline.
8. **Activate 3-layer cross-reference lifecycle** (P9 → v1): requires corpus-maintainer role assignment (S7). Citation-health warning path activated.
9. **Enable equity gate and staged evaluation** (P11, P13 → v1): per-band and per-language deltas monitored. Ablation matrix completed.
10. **Apply governance controls** (P12 → v1): PII scan, `rts_its_status` 5-BD SLA, formal risk-owner assignment (S6) for all residual risks.

### 8.6 Estimated effort and risk posture

- **Effort envelope**: pilot is estimated at **20–30% of v1 effort**, dominated by the three costs that do not scale with reductions — runtime integration (.NET 9 + ONNX), Qdrant collection setup, evaluation harness. Savings come from corpus authoring (20 vs ~1000 chunks), query set (20 vs 53+), no multilingual, no lifecycle, no calibration studies.
- **Risk posture**: the pilot accepts **no compliance risk** because it is not a production slice. Pilot output is evidence, not a retrieval service for end users. Any incidental use of pilot output for compliance purposes is explicitly out of scope.
- **Non-goal**: the pilot does not aim to demonstrate a viable MVP for stakeholder demo. Attempting to repurpose the pilot as a demo environment would re-introduce exactly the reductions that make it a measurement instrument.

### 8.7 Open questions the pilot does not resolve

The following remain unresolved after pilot and must be addressed in v1 planning:

- **S6** (risk owner assignment), **S7** (corpus maintainer role) — organizational decisions, unaffected by pilot outcome.
- **S9** (`is_authoritative_language` scope expansion) — only relevant once FINMA is added in v1.
- **Reranker detailed evaluation** — deferred to a future council per Section 6; pilot does not exercise this component.
- **Production monitoring and drift detection** — out of scope for both pilot and v1 Stage 1.

---

## 9. Post-council revision — v1 corpus language (IT → DE)

**Status**: Post-memo correction. The council deliberation (Rounds 1–2, Phase A–D, Lens Pass) was completed with corpus language = IT as a working assumption carried from the original problem frame. Post-memo review with the target institution surfaced that this assumption does not match the operating profile of the target bank. This section records the revised decision; Sections 1–8 are preserved unchanged as the historical record of the deliberation that produced the superseded baseline.

### 9.1 Trigger and institutional context (clarified post-council)

The council's problem frame did not elicit the linguistic profile of the target institution explicitly. Post-memo clarification established:

- **Target institution type**: Swiss universal / cantonal bank operating primarily in DE-speaking cantons
- **Compliance writing capacity**: DE-native; no IT authoring capacity at scale
- **Compliance Officer query language (daily operation)**: DE primarily; FR secondarily (Suisse Romande); EN for international-business edge cases
- **Market linguistic distribution (CH)**: DE ~63%, FR ~23%, IT ~8%, EN (business only) — target institution's customer base concentrated in the DE majority

Under these conditions, the IT-corpus choice produces a retrieval profile in which ~92% of production queries are cross-lingual against the corpus, and the highest-criticality profile (Compliance Officer on FINMA) operates entirely in cross-lingual mode against a non-authoritative corpus language. This inverts the intended risk posture.

### 9.2 Decision revised

**v1 monolingual corpus language: IT → DE.**

Rationale (ordered by weight):

1. **FINMA authoritative match**. Corpus=DE + jurisdiction=CH + language=DE evaluates `is_authoritative_language=true` natively for FINMA content. The highest-criticality retrieval case (CO on FINMA Rz.) becomes same-language, not cross-language. R1 (obligation hallucination) and R4 (normative-force conflation) residuals drop materially for the Govern band.
2. **DORA authoritative status preserved**. DORA is published natively in DE as one of the 24 EU official authoritative language versions. No loss of regulatory authoritativeness relative to the IT-corpus choice.
3. **Query-corpus language match on the primary cell**. CO×DE becomes same-language retrieval on the highest-volume production cell. The pilot baseline measured there is the literal v1 production floor, not a proxy extrapolated through cross-lingual penalty.
4. **Compliance-writer alignment**. Authoring cost reduces by matching the native language of the maintaining team; S7 (corpus maintainer role) becomes easier to staff because the role description aligns with natural skill distribution in a DE-speaking Swiss bank.
5. **Retrieval-quality neutrality**. MIRACL BGE-M3 DE ~0.647 vs IT ~0.654. Difference within noise; no retrieval-quality argument against the switch.
6. **XLM-RoBERTa lexical coverage**. Swiss banking DE terminology ("aufsichtsrechtliche Bestimmung", "Bankkundengeheimnis", "Geldwäschereigesetz", FINMA Rz. vocabulary) has materially higher training coverage in the underlying tokenizer than equivalent IT banking lexicon — a secondary but non-trivial sparse-arm benefit.

### 9.3 Impacts on earlier sections (flagged for re-review, not rewritten)

Sections 1–8 are preserved as-is. The following deltas apply when those sections are read under the revised decision:

| Section | Change required | Nature |
|---------|-----------------|--------|
| §1 In-scope / known unknowns | S1 (corpus language policy) effectively **resolved** — corpus=DE, monolingual, FR companion path conditional. S2 (query distribution) partially clarified: CO=DE, Stakeholder=FR, Developer=EN. | Factual update |
| §2.7 Corpus governance | "Monolingual IT corpus" → "Monolingual DE corpus". Companion-translation path (Option C) targets **FR**, not DE, if CO×FR equity gate fails. | Substantive rewrite needed before v1 authoring |
| §2.2 Sparse strategy | Canonical citation normalization patterns must handle FINMA Rz. as first-class (was treated alongside DORA Art.); DORA DE citation form ("Artikel 17 Absatz 1 Buchstabe a") must be added to the 10-pattern list. | Pattern-list expansion |
| §2.6 Payload schema | `is_authoritative_language` derivation rule unchanged; its practical effect shifts — TRUE becomes the common case rather than the exception. Generation-layer disclaimer surface reduces materially. | No schema change; behavioural change |
| §3.1 Golden queries | Language distribution recalibrates. CO: DE ≥7 (same-language FINMA primary), FR ≥2 (cross-lingual non-authoritative translation), EN ≥2 (DORA international), IT ≤1 (Ticino edge case, optional). FR minimum across all profiles raises from ≥4 to **≥6** because FR is now the primary cross-lingual stress case. | Golden-set rebalancing |
| §3.2 Thresholds | CO×DE becomes the same-language high-ceiling cell: recalibrate Tier 2 to Govern nDCG@10 ≥ **0.82** (was 0.78 reflecting IT cross-lingual penalty), Govern MRR ≥ **0.85** (was 0.82). CO×FR carries the cross-lingual penalty band: nDCG@10 ≥ 0.72, language delta ≤ 0.12. | Threshold retightening on primary cell |
| §4 Risk register | R1, R4 residuals reduce for Govern band (same-language on FINMA). R7 (cross-lingual sparse mismatch) shifts burden from DE→IT corpus mismatch to FR→DE / IT→DE / EN→DE mismatches — smaller volume, still monitored. R10 (ghost FINMA 2008/21) unchanged. | Residual downgrades for R1, R4; scope shift for R7 |

### 9.4 Pilot scope reduction — revised ("FINMA DE-only slice")

Replaces the key reductions of §8. Unchanged reductions (P4 corpus size, P5 sparse=BM25, P6 fusion=RRF, P7 no reranker, P8 payload reduced, P9 no cross-refs, P11 flat gates, P12 no governance, P13 single ablation) remain valid.

| Ref | Revised | Rationale |
|-----|---------|-----------|
| **Pilot name** | "FINMA DE-only slice" (was "DORA IT-only slice") | Aligns pilot with CH-primary regulator and production language |
| **P1 Regulation scope** | **FINMA Circular 2023/1, Rz. 74–88 (ICT outsourcing & third-party risk)** (was DORA Art. 17–23) | FINMA is the CH primary regulator; Rz. 74–88 topically overlaps with DORA Art. 28–30 enabling future cross-reference exercises in v1.1; FINMA Rz. citation format is the highest-value normalization pattern to validate early |
| **P2 Language** | **DE corpus + DE queries only** (was IT+IT) | Primary production cell same-language; pilot output = v1 floor directly, no proxy extrapolation |
| **P3 Profiles** | Unchanged: CO (Govern) + Dev (Build) | — |
| **P10 Golden queries** | 10 CO (DE on FINMA Rz. 74–88) + 10 Dev (DE on FINMA Rz. 74–88) + 1 adversarial FM-06 | Same structure, different language |
| **§8.4 Exit gates** | **Green**: Recall@10 ≥ 0.82, MRR ≥ 0.72, p95 ≤ 400 ms, RAM ≤ 2.5 GB. **Yellow**: Recall@10 in [0.72, 0.82). **Red**: Recall@10 < 0.72. | Same-language DE on FINMA has higher realistic ceiling than cross-lingual IT had; the gate is tightened accordingly. A Yellow/Red outcome now points to pipeline or deployment, not language (attribution ambiguity removed because language is no longer a confound in the pilot). |

### 9.5 Revised pilot → v1 re-introduction sequence

Replaces §8.5. The order changes because the corpus language is no longer the first variable to reverse:

1. **Expand payload schema** (P8 → v1): 6 → 13 indexed fields. Re-ingestion of DE FINMA pilot corpus.
2. **Add DORA DE corpus** (P1 → v1): triggers `jurisdiction` filter (EU vs CH), expands canonical citation patterns to cover DORA DE format. Corpus stays monolingual DE.
3. **Add remaining 5 profiles with DE golden queries** (P3, P10 → v1): 20 → 53 queries; Direct-band gates activated.
4. **Introduce multilingual queries (FR/IT/EN against DE corpus)** (P2 → v1): cross-lingual testing begins here. Language equity gate activated. FR is the primary stress case; IT and EN are secondary.
5. **Introduce BGE-M3 native sparse** (P5 → v1): contingent on R-EMB-01 spike outcome.
6. **Switch RRF → DBSF + calibrated abstention** (P6 → v1).
7. **Add bge-reranker-v2-m3** (P7 → v1).
8. **Activate 3-layer cross-reference lifecycle** (P9 → v1): requires S7 (corpus maintainer) role assignment.
9. **Enable equity gate and staged evaluation** (P11, P13 → v1).
10. **Apply governance controls** (P12 → v1).
11. **(New) Companion FR translation of high-traffic procedures** (v1.1, conditional): activated only if v1 FR cross-lingual equity test fails (max language delta > 0.12). IT translation deferred to v2 if Ticino market expansion becomes a priority.

### 9.6 What the revised pilot validates that the original did not

- **Primary production retrieval cell directly**: CO×DE on FINMA is the single highest-volume, highest-criticality production cell. The revised pilot measures it natively.
- **FINMA Rz. citation normalization on authoritative text**: DORA Art. format is well-structured; FINMA Rz. is the genuinely novel normalization challenge. Validating it first de-risks a v1-specific failure mode earlier.
- **Authoritative-language path behaviour**: `is_authoritative_language=true` is exercised as the common case, surfacing any bugs in the derivation rule under normal conditions (the original pilot's IT corpus would have exercised this only in the rare IT+CH combination).
- **Native lexicon coverage on the production language**: XLM-RoBERTa on Swiss banking DE is the actual production condition; validating it removes a lexicon-based attribution ambiguity entirely.

### 9.7 What still requires council re-endorsement

The revision above is a post-memo correction driven by institutional context that the council did not have. The following items should be re-endorsed (formally or informally) before v1 authoring begins:

- **§2.7 rewrite** to state DE as monolingual baseline, FR as companion-translation target
- **§3.1 golden-set rebalancing** with DE-primary / FR-secondary distribution
- **§3.2 threshold recalibration** for the same-language primary cell
- **Canonical citation pattern list expansion** to first-class FINMA Rz. and DORA DE patterns
- **Risk register residual downgrades** for R1, R4 on Govern band

No new council session is strictly required — a lightweight async sign-off by the five original lanes (RDA, KA, RE, UPA, CRO) on this §9 is sufficient, given that the architectural decisions (embedding, sparse, fusion, payload schema, chunking, evaluation framework) are **unchanged** by this revision. Only the language instantiation shifts.
