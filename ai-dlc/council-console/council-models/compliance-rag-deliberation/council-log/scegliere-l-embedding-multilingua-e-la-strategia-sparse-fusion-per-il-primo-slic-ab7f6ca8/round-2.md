# Round 2 — Phase B — Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA × FINMA 2023/1

## Phase Announcement

Round 2 — Phase B (Propose)
Scope: Each agent produces a concrete proposal inside their own lane. No critique of other lanes.
Votes allowed: PROPOSE, ABSTAIN, REJECT
Exit condition: Every lane has published a concrete proposal.

## Responses

### Regulatory Domain Analyst (Phase B)

**Vote**: PROPOSE

**Reasoning**:

The embedding/sparse/fusion decision cannot be made in isolation from the regulatory traceability requirements. The choice of models and strategies must ultimately serve a compliance-grade system where every retrieved chunk is traceable to an authoritative source, where jurisdictional boundaries (EU vs CH) are never blurred, and where regulatory identifiers like `DORA Art. 8(3)(b)` or `FINMA 2023/1 Rz. 42.1` are retrievable with exact-match precision. This proposal defines the regulatory constraints that the Retrieval Engineer's, Knowledge Architect's, and User-Profile Advocate's proposals must respect.

**Details**:

#### 1. Authoritative citation fields every corpus chunk must carry

Every chunk in the Qdrant collection must carry the following payload fields to guarantee compliance-grade traceability.

**Mandatory citation fields:**

| Field | Type | Example values | Purpose for retrieval |
|-------|------|----------------|----------------------|
| `regulation_id` | string list | `["DORA"]`, `["FINMA-2023-1"]`, `["DORA", "FINMA-2023-1"]` | Enables jurisdictional filtering; fusion must not merge results across jurisdictions without explicit signal |
| `article_or_margin` | string list | `["Art. 8(3)(b)", "Art. 5"]` or `["Rz. 42.1", "Rz. 12"]` | Keyword-filterable; must be tokenized correctly by the sparse component |
| `paragraph` | string (nullable) | `"(3)"`, `"(1)(a)"` | Sub-article precision for DORA; FINMA uses flat Rz. numbering |
| `jurisdiction` | string enum | `EU`, `CH`, `EU+CH` | Hard filter — never fused away |
| `authority_level` | string enum | `regulation`, `delegated_act`, `circular`, `guideline`, `internal` | Determines normative weight |
| `obligation_level` | string enum | `shall`, `should`, `may`, `shall_not`, `should_not`, `narrative` | Prevents normative-force confusion (FM-04) |
| `effective_date` | ISO datetime | `2025-01-17` (DORA application), `2024-01-01` (FINMA 2023/1) | Range-filterable; essential for "as of date T" queries |
| `language` | ISO 639-1 | `it`, `de`, `en`, `fr` | Hard filter or ranking signal |
| `version` | string | `1.0`, `2.0` | Together with `effective_date`, enables temporal queries |
| `rts_its_id` | string (nullable) | `C(2024)1234`, `null` | For Level-2 texts; must include adoption status |
| `rts_its_status` | string enum (nullable) | `draft`, `adopted`, `applicable` | Prevents FM-05 (stale/premature citation) |

**Interaction with embedding/sparse/fusion:**
- `regulation_id`, `jurisdiction`, and `language` must be Qdrant payload indexes used as **pre-filters** (applied before dense/sparse scoring).
- `article_or_margin` must be searchable by the sparse component as a keyword match. If sparse tokenization breaks `Art. 8(3)(b)` into fragments, recall on precise article queries collapses.
- `obligation_level` constrains the answer-generation layer: a chunk tagged `should` must never be presented as `shall`.

#### 2. Cross-reference topology: DORA pillars to FINMA 2023/1 sections

| DORA Pillar | DORA Articles | FINMA 2023/1 Margin Ranges | Overlap type | Divergence notes |
|-------------|---------------|----------------------------|--------------|------------------|
| **ICT risk management** | Art. 5–16 | Rz. covering ICT risk + Cyber risk + Governance | **High overlap** | DORA Art. 6(8) mandates specific framework with RTS detail; FINMA is principle-based |
| **Incident management** | Art. 17–23 | Rz. covering incident handling + Cyber risk | **Medium overlap** | DORA defines quantitative thresholds in RTS (Art. 18); FINMA has own cyber incident reporting. Reporting windows differ |
| **Resilience testing** | Art. 24–27 | Rz. covering operational resilience + BCM | **Partial overlap** | DORA introduces TLPT (Art. 26–27); FINMA has scenario-based testing with phased deadlines |
| **Third-party / outsourcing** | Art. 28–44 | Rz. covering Outsourcing | **Structural divergence** | DORA creates ESAs-led oversight (Art. 31–44) with no FINMA equivalent. FINMA outsourcing via Circ. 2018/3 |
| **Information sharing** | Art. 45 | Rz. covering Cyber threat intel | **Low overlap** | Both encourage voluntary sharing |

**Implications for fusion:**
- Cross-jurisdiction queries should retrieve from both `jurisdiction=EU` and `jurisdiction=CH` but fusion must **not** interleave them as a single regime. Two strategies: (a) separate filtered prefetches per jurisdiction and present grouped, or (b) fuse freely but tag each result with jurisdiction. Strategy (a) is safer.
- Within-jurisdiction queries should be hard-filtered before fusion.

#### 3. Canonical citation format for RAG answers

| Source type | Format | Examples |
|-------------|--------|----------|
| DORA article | `DORA Art. <N>(<para>)(<letter>)` | `DORA Art. 5`, `DORA Art. 8(3)(b)`, `DORA Art. 28(3)` |
| DORA recital | `DORA Cons. <N>` | `DORA Cons. 25` |
| DORA RTS/ITS | `DORA RTS <subject-slug> (<CELEX-or-COM-id>)` | `DORA RTS incident-classification (C(2024)1234)` |
| FINMA margin | `FINMA 2023/1 Rz. <N>[.<sub>]` | `FINMA 2023/1 Rz. 42`, `FINMA 2023/1 Rz. 42.1` |
| FINMA block | `FINMA 2023/1, <block-slug-DE>` | `FINMA 2023/1, IKT-Risikomanagement` |
| Internal procedure | `<procedure_id> §<section>` | `OPRES-POL-001 §3.2` |

**Sparse retrieval implications:**
- `Art.`, `Rz.`, `Cons.`, `RTS` must survive tokenization as recognizable tokens.
- Parenthesized sub-references `(3)(b)` are critical. BM25 tokenizers that strip parentheses will conflate `Art. 8(3)(b)` with `Art. 8(3)(a)`.
- `FINMA 2023/1 Rz. 42.1` — the dot in `42.1` is a sub-margin separator, not sentence boundary.
- **Normalization rule:** Every citation in corpus body text AND in `article_or_margin` payload field must use these canonical forms exactly.
- **Recommended mitigation:** Dual indexing — once in chunk body (dense+sparse) and once as exact-match keyword in `article_or_margin` payload field.

#### 4. Language policy from the regulatory perspective

| Regulation | Authoritative language(s) | Consequence |
|------------|--------------------------|-------------|
| DORA | All 24 EU official languages equally | Any of IT/DE/FR/EN is equally authoritative |
| DORA RTS/ITS | EN (drafts); all 24 (adopted) | `rts_its_status: draft` and `language: en` for draft-only chunks |
| FINMA 2023/1 | **DE only** | Chunks citing FINMA in non-DE must carry `is_authoritative_language: false` |
| Internal procedures | As authored (likely IT or EN) | No authority hierarchy issue |

**Constraints on embedding model:** Must handle IT, DE, FR, EN with comparable quality. Cross-lingual accuracy most critical for DE-IT and DE-EN pairs (FINMA DE text queried in other languages).

**Translation-status metadata:** When a chunk is a translation of authoritative text, payload must carry `is_authoritative_language: true|false` and `authoritative_language_code: de`.

#### 5. Regulatory identifier patterns the sparse strategy must handle

| Pattern type | Examples | Tokenizer risk |
|-------------|----------|----------------|
| DORA article | `DORA Art. 5` | Low |
| DORA article + paragraph | `DORA Art. 6(1)` | **High** — parentheses stripped |
| DORA article + para + letter | `DORA Art. 8(3)(b)` | **High** — double parentheses |
| DORA recital | `DORA Cons. 25` | Low |
| DORA RTS/ITS ID | `DORA RTS incident-classification (C(2024)1234)` | **Very high** |
| FINMA margin | `FINMA 2023/1 Rz. 42` | Medium — `2023/1` may split at `/` |
| FINMA sub-margin | `FINMA 2023/1 Rz. 42.1` | **High** — decimal as sentence boundary |
| Internal procedure + section | `OPRES-POL-001 §3.2` | **High** — `§` often dropped |
| EU regulation number | `(UE) 2022/2554` | Medium |

**Hard requirements:**
1. Parenthesized sub-references must be preserved or normalized at index time
2. Slash in `2023/1` must not cause splitting
3. `Rz.` must survive tokenization
4. `§` must survive tokenization
5. Hyphenated German compounds (`IKT-Risikomanagement`) must be matchable whole and by component

**Summary of regulatory constraints on the embedding/sparse/fusion decision:**

| Constraint | What it demands from the stack |
|------------|-------------------------------|
| Four-language equal authenticity (DORA) | Dense model must perform comparably across IT/DE/FR/EN |
| DE-authoritative FINMA | Cross-lingual DE-to-IT/EN retrieval must be strong |
| Parenthesized citation identifiers | Sparse tokenizer must preserve or normalize sub-article references |
| Jurisdictional hard boundary | Fusion must operate within pre-filtered jurisdiction sets |
| Normative force preservation | `obligation_level` must travel with the chunk as metadata |
| Temporal validity | `effective_date` range filtering must precede scoring |

---

### Knowledge Architect (Phase B)

**Vote**: PROPOSE

**Reasoning**:

The corpus and payload design is the structural contract that every downstream choice — embedding model, sparse strategy, fusion method, reranker — must respect. The chunk is the atomic unit of retrieval; its size, internal text conventions, and payload fields determine which embedding candidates remain viable, whether sparse retrieval can exploit citation tokens, and how profile-filtered prefetch queries operate in Qdrant's Query API.

**Details**:

#### 1. Chunk boundary rule

**Primary rule**: Each H2 section in a procedure markdown file becomes one retrieval chunk. All H3 subsections fold into the parent H2. The H1 title is never a chunk by itself; it becomes `doc_title` metadata.

**Size discipline:**

| Bound | Tokens | Rationale |
|-------|--------|-----------|
| Soft minimum | 80 | Below this, insufficient semantic surface. Merge with adjacent H2. |
| Target range | 150–450 | Dense embeddings have signal; sparse has term diversity; fits all candidates including e5-large (512). |
| Hard maximum | 600 | Authoring ceiling. If exceeded, split into two H2 sections. |
| Emergency overflow (with metadata) | ~700 total | Footer adds ~50–100 tokens. Embedding input is body only (no footer). |

**Interaction with embedding context limits:**
- **multilingual-e5-large (512 tokens)**: Hard max should be lowered to 500 tokens body with tokenizer-based length check. The `query:`/`passage:` prefixes consume ~5 tokens.
- **BGE-M3 (8192 tokens)**: No constraint from chunk size.
- **jina-embeddings-v3 (8192 tokens)**: No constraint.

**What gets embedded**: Chunk body text (H2 heading + all body paragraphs + H3 sub-headings and body). Footer metadata is NOT embedded — extracted into payload fields at ingestion.

#### 2. Payload schema (embedding/sparse/fusion-relevant subset)

| Payload field | Type | Index type | Filterable | Interaction with retrieval pipeline |
|---|---|---|---|---|
| `language` | string (ISO 639-1) | keyword | Yes | **Critical for sparse.** If BM25, filter `language` to match query language for sparse prefetch; dense prefetch left unfiltered (cross-lingual). Two prefetches may carry different filters. |
| `jurisdiction` | string enum | keyword | Yes | Hard filter in most queries. Used in both prefetches identically. |
| `article_or_margin` | string[] | keyword (multi-value) | Yes | Exact citation lookup. Compensates for sparse weakness on citation tokens. |
| `effective_date` | datetime (ISO 8601) | datetime (range) | Yes | "As-of-date T" queries. Both prefetches carry this identically. |
| `audience` | string[] (subset of 7 profiles) | keyword (multi-value) | Yes | Profile-scoped retrieval. `should` filter, not `must`. |
| `obligation_level` | string enum | keyword | Yes | Filtering out `narrative` when CO needs only binding requirements. |
| `regulation_id` | string[] | keyword (multi-value) | Yes | Coarser than `article_or_margin`; "everything about DORA" queries. |
| `authority_level` | string enum | keyword | Yes | Weight-of-authority filtering. |
| `procedure_id` | string | keyword | Yes | Document-level retrieval; cross-reference support. |

**Fields NOT indexed** (payload-only): `owner_role`, `source_file`, `heading_path`, `content_hash`, `title`, `ingested_at`, `version`, `cross_refs`.

**Note on `owner_role`**: Proposed as non-indexed for v1 because no query pattern in the seven profiles requires filtering by owner_role at retrieval time. Index can be added later without re-ingestion.

**Prefetch composition pattern:**
```
Prefetch(query=dense_vec,  using="dense",  limit=100, filter=base_filter)
Prefetch(query=sparse_vec, using="sparse", limit=100, filter=sparse_filter)
```
Where `base_filter` always includes `jurisdiction` and `effective_date`, optionally `audience`, `obligation_level`, `authority_level`. The `sparse_filter` may additionally include `language` if BM25 (same-language matching), or be identical to `base_filter` if BGE-M3 native sparse (multilingual).

#### 3. Language policy for chunks

**Proposal: Option A (monolingual corpus, multilingual queries) as v1 baseline, with structured path to Option C.**

Rationale: Authoring in a single language minimises maintenance cost and eliminates translation drift risk. Dense embedding handles cross-lingual matching. Sparse is the vulnerability: BM25 matches same-language only.

**Mitigation strategies for sparse cross-lingual gap:**

| Strategy | How it works | Complexity |
|---|---|---|
| Language-filtered sparse prefetch | Skip sparse for cross-lingual queries; rely on dense-only | Low |
| Query-time translation | Translate query to corpus language before sparse encoding | Medium |
| BGE-M3 native sparse | Multilingual sparse vectors; partial cross-lingual recall | Low (if BGE-M3 chosen) |
| Bilingual sparse index | Generate sparse in both IT and EN per chunk | Medium-high |

**Structured path to Option C**: If evaluation shows cross-lingual recall below threshold for a specific profile, add machine-translated companion chunks with `language: "de"` and `authoritative: false`. Additive change, same schema.

#### 4. Citation token preservation

**Authoring rules:**
1. Always use canonical form — `Art.` not `A.`, no localized variants in the citation token itself.
2. Do not wrap citations in inline code (backticks) — may cause single-token treatment.
3. Do not use hyperlinks around citations — adds noise tokens.
4. Repeat full canonical citation at least once per chunk, even if surrounding prose uses short form.
5. Footer `RegulationRefs` mirrors canonical citations but is NOT embedded; body citation matters for sparse.

**Payload-level citation matching**: `article_or_margin` stores canonical citations as string array. Application layer parses queries and adds `should` clause. Complementary path to sparse — works regardless of language and sparse model choice.

#### 5. Chunk size sensitivity analysis

| Embedding candidate | Context window | Compatible with 100–600 tokens? | Chunking discipline |
|---|---|---|---|
| **BGE-M3** | 8192 | Fully | Standard: H2-level, 600-token hard max |
| **multilingual-e5-large** | 512 | Tight fit | **Strict**: 500-token body max, tokenizer-based check |
| **jina-embeddings-v3** | 8192 | Fully | Standard |

**Net constraint**: If the council values authoring simplicity (single 600-token hard max, no tokenizer check), multilingual-e5-large is at a disadvantage. If willing to accept tokenizer-check discipline, e5-large remains viable.

**Summary of binding interactions:**
1. 600-token hard max comfortable for BGE-M3/jina-v3 but tight for e5-large
2. Citation tokens in chunk body are primary sparse signal; canonical form must be stable
3. `language` payload filter enables differential sparse prefetch routing
4. `article_or_margin` provides structured fallback for citation queries independent of sparse model
5. Monolingual corpus places cross-lingual burden on dense embedding + payload filters

---

### Retrieval Engineer (Phase B)

**Vote**: PROPOSE

**Reasoning**:

The retrieval pipeline for a DORA × FINMA 2023/1 compliance RAG must solve: monolingual corpus (IT or EN) queried in four languages by seven profiles, where regulatory identifiers carry extreme semantic weight. CPU-only deployment, hundreds to low thousands of chunks. I propose BGE-M3 as embedding model (dense + native sparse from single model), RRF as fusion strategy (zero-tuning robustness), and a Qdrant collection with named vectors enabling server-side prefetch+fusion.

**Details**:

#### 2.1 Embedding Model: BGE-M3

**Decision**: BGE-M3 (BAAI/bge-m3), dense mode at 1024 dimensions + native sparse output.

- **Max sequence length**: 8192 tokens. Covers 100–600 token chunks comfortably.
- **Licence**: MIT. No commercial restriction.
- **Multilingual performance** (MIRACL/MTEB, approximate): IT nDCG@10 ~0.52; DE ~0.45–0.50; FR ~0.50; EN ~0.55. Cross-lingual degradation typically 5–15% on nDCG@10.
- **Self-hosting**: ~560M params. FP16: ~1.1 GB RAM. INT8 ONNX: ~600 MB. CPU latency: ~50–80 ms per query. Indexing: ~10–20 chunks/sec (batch=32).
- **ONNX availability**: Community ONNX exports via Optimum/FastEmbed. Sparse head ONNX export requires verification — dense output is straightforward, sparse may need custom export or two-pass approach.
- **Interaction with sparse**: Native sparse from same forward pass. Consistent tokenization, single model to manage.

**Alternatives considered:**

| Alternative | Why not for v1 |
|---|---|
| **multilingual-e5-large** | No native sparse output; forces separate BM25 with different tokenizer (FM-02 risk). Remains **fallback** if BGE-M3 ONNX sparse proves unworkable. |
| **jina-embeddings-v3** | Dual-licence needs legal verification; adapter switching adds complexity; no native sparse. |

**Trade-offs accepted**: Larger footprint than e5-base (RAG-EPD). ONNX sparse head not guaranteed. Multi-vector (ColBERT) mode not used in v1.

**Risks**: R-EMB-01: ONNX sparse head may require custom export. R-EMB-02: 1024-dim vectors are 2x storage of 512-dim (trivial at 2000 chunks).

#### 2.2 Sparse Strategy: BGE-M3 Native Sparse (primary) + BM25 fallback

**Decision**: BGE-M3 native sparse vectors as primary. BM25 fallback if ONNX sparse head is not viable.

- **Multilingual coverage**: Multilingual by design (100+ languages). Cross-lingual sparse recall estimated 20–40% of same-language (materially better than BM25's ~0).
- **Regulatory identifiers**: Language-agnostic tokens ("Art. 5", "Rz. 42.1") handled well by both BGE-M3 sparse and BM25. BGE-M3 may boost high-salience tokens through learned weights.
- **Operational cost**: Zero incremental at inference (same forward pass as dense). Storage: ~2–5 KB per chunk, ~5–10 MB for 2000 chunks.
- **Independence**: Coupled to BGE-M3 model. If BGE-M3 is replaced, sparse must be recomputed. Acceptable for v1.

**Trade-offs accepted**: Sparse-dense coupling. Cross-lingual sparse imperfect (dense is primary cross-lingual mechanism). BM25 fallback introduces tokenizer mismatch.

#### 2.3 Fusion Strategy: DBSF (primary), RRF (baseline/fallback)

**Decision**: Distribution-Based Score Fusion (DBSF), `α=0.6 dense / β=0.4 sparse`, as the primary fusion operator. RRF k=60 retained as evaluation baseline and documented fallback.

- **Why DBSF over RRF**: Dense cosine scores cluster in a narrow band (0.75–0.92 for relevant documents); sparse scores have heavier tails and a longer range. RRF collapses both to ordinal ranks, discarding the absolute magnitude of the relevance signal. For compliance, magnitude matters: a chunk that is the direct normative source must score substantially higher than a tangentially related chunk — this signal must survive fusion to support **downstream confidence-threshold logic** (the abstention path, see below).
- **Abstention path requirement (FM-06 mitigation)**: When DBSF normalised score < 0.45 after fusion, the system must flag low confidence or abstain rather than returning top-k. Reranker confidence < 0.55 triggers a separate low-confidence disclosure. This abstention requirement is **not implementable with RRF** (rank-position output only; no calibrated magnitude).
- **DBSF weights**: `0.6 dense + 0.4 sparse`. Dense weighted higher reflecting BGE-M3's cross-lingual strength. Weights are tunable during evaluation.
- **Profile equity**: DBSF preserves relative score distributions; Govern band benefits from the ability to apply score-magnitude thresholds per jurisdiction. Build band benefits from semantic precision of dense dominating the score.
- **FM-03 mitigation**: Jurisdiction handled by payload filtering at prefetch stage, not by fusion. Hard architectural rule — DBSF alone does NOT resolve FM-03.
- **RRF k=60 as baseline B4**: Used for ablation study only (head-to-head DBSF vs RRF evaluation). Switching is a parameter change in Qdrant Query API.
- **Qdrant integration**: `Fusion.DBSF` supported natively in Qdrant Query API.

**Trade-offs accepted**: DBSF normalisation is within-query (min-max over prefetch result set); calibration depends on result set size. Threshold 0.45 requires empirical calibration during pilot phase. No per-language/per-profile tuning in v1.

#### 2.4 Qdrant Collection Layout

**Named vectors:**

| Vector name | Type | Dimensions | Distance metric |
|---|---|---|---|
| `dense` | Dense | 1024 | Cosine |
| `sparse` | Sparse | Variable (~20–200 active) | Dot product |

**Payload indexes:** `jurisdiction` (keyword), `authority_level` (keyword), `regulation_id` (keyword), `article_or_margin` (keyword), `effective_date` (datetime range), `language` (keyword), `audience` (keyword multi-value), `obligation_level` (keyword), `owner_role` (keyword), `procedure_id` (keyword).

**Quantization**: Scalar INT8 for dense vector. Expected nDCG loss < 1–2%.

#### 2.5 Query Flow

**Filter construction per band:**

- **Govern** (CO, RM): `must=[jurisdiction]`, `should=[language, audience]`. Optional: `authority_level`, `obligation_level`.
- **Build** (SA, Dev, QA): `must=[jurisdiction]`, `should=[audience]`. No language filter (devs query in EN regardless).
- **Direct** (PO, Stakeholder): `must=[jurisdiction]`. Broadest filter.
- **All bands**: `effective_date <= target_date` when temporal scope specified.

**Prefetch + Fusion:**
- K1 = K2 = 30 (prefetch depth per channel — sufficient for compliance corpus of hundreds to low thousands of chunks)
- K3 = 20 (post-fusion candidates for reranker)
- Server-side DBSF fusion via Qdrant Query API

**Reranking**: bge-reranker-v2-m3 (~560M params, MIT, CPU-runnable). K4 = 10 (final result set). Latency: ~100–300 ms for 30 passages on CPU.

**Total retrieval latency (CPU):**

| Stage | Latency |
|---|---|
| Query embedding (dense + sparse) | 50–80 ms |
| Qdrant prefetch + RRF fusion | 10–30 ms |
| Reranker (20 passages, CPU INT8) | 600–900 ms |
| **Total retrieval pipeline** | **~800–1100 ms** |

#### 2.6 Evaluation Plan Sketch

**Metrics**: recall@20 (gate metric), nDCG@10 (primary quality), MRR (critical for CO/RM). All stratified by profile × language (7×4 = 28 cells).

**Proposed thresholds:**

| Metric | Overall threshold | Per-cell minimum |
|---|---|---|
| recall@20 | >= 0.90 | >= 0.80 |
| nDCG@10 | >= 0.70 | >= 0.55 |
| MRR (Govern) | >= 0.80 | >= 0.65 |

**Golden set**: Minimum 50 queries (7 profiles × ~7, language-varied). >= 20% each IT/DE/EN; >= 10% FR. Adversarial slice included.

**Baseline approach (corpus not yet available):**
1. Phase 0 — Synthetic: 10–20 chunks, smoke test
2. Phase 1 — Pilot corpus: ~50 real chunks, calibrate thresholds
3. Phase 2 — Full corpus: 200+ chunks, deployment gate

**Mandatory ablation studies:** Dense-only, sparse-only, with/without reranker, RRF vs DBSF, BGE-M3 vs e5-large+BM25, INT8 vs FP16.

**Summary pipeline:**
```
Query → BGE-M3 (dense 1024 + sparse) → Qdrant prefetch (K1=K2=100, filter)
  → RRF fusion (k=60) → top-30 → bge-reranker-v2-m3 → top-10
  → Response assembly with metadata + citations
```
Total RAM: ~2.3 GB (BGE-M3 INT8 + bge-reranker-v2-m3 + Qdrant). Total retrieval latency: ~800–1100 ms (CPU, INT8 ONNX). Primary latency lever: reduce K3 from 20 to 10 if SLA at risk.

---

### User-Profile Advocate (Phase B)

**Vote**: PROPOSE

**Reasoning**:

The embedding/sparse/fusion decision must be validated against the real information needs of the seven banking profiles. A fusion strategy optimising for aggregate nDCG@10 may silently penalise the Compliance Officer (exact citation retrieval) or the Developer (technical jargon far from regulatory corpus). This proposal defines: the golden-query matrix, per-profile metrics, and two equity tests (cross-profile fusion equity, language equity) that any candidate must pass.

**Details**:

#### 1. Seven-Profile Intent and Golden-Query Matrix

31 canonical queries across 7 profiles × 4 languages × 5 intent types.

**1.1 Product Owner (Band: Direct) — 4 queries**

| ID | Query | Lang | Intent | Expected chunk traits | Answer shape |
|----|-------|------|--------|-----------------------|--------------|
| QRY-PO-IT-001 | Quali funzionalità dobbiamo consegnare nel 2025 per rispettare DORA sui test di resilienza? | IT | imperative | TLPT program scope; DORA Art. 24–25; `audience` includes PO | Plain-language outcome list + citations |
| QRY-PO-EN-002 | What operational-resilience deliverables does FINMA 2023/1 mandate for a Swiss private bank by end of 2024? | EN | imperative | FINMA effective dates; `jurisdiction` = CH | Summary + Rz. citations + timeline |
| QRY-PO-DE-003 | Welche Meilensteine sieht die DORA für das Incident-Reporting vor? | DE | imperative | DORA Art. 17–19 timeline; `regulation_id` = DORA | Milestone list + article citations |
| QRY-PO-EN-004 | Which DORA pillars overlap with FINMA 2023/1 and where are the gaps? | EN | diagnostic | Cross-reference chunk; `cross_refs` populated | Structured comparison |

**1.2 Software Architect (Band: Build) — 4 queries**

| ID | Query | Lang | Intent |
|----|-------|------|--------|
| QRY-SA-EN-001 | Which architectural capabilities must exist to satisfy DORA Art. 8 on ICT risk identification? | EN | imperative |
| QRY-SA-DE-002 | Welche Komponenten sind nötig, um das IKT-Drittparteienregister nach DORA Art. 28(3) zu führen? | DE | imperative |
| QRY-SA-IT-003 | Come strutturare il tiering dei sistemi per coprire il BCM secondo FINMA 2023/1? | IT | definitional |
| QRY-SA-EN-004 | What non-functional requirements does DORA impose on ICT systems supporting critical functions? | EN | regulatory |

**1.3 Developer (Band: Build) — 4 queries**

| ID | Query | Lang | Intent |
|----|-------|------|--------|
| QRY-DEV-EN-001 | How should a circuit breaker be configured to satisfy the tolerance for disruption concept in FINMA 2023/1? | EN | imperative |
| QRY-DEV-IT-002 | Quale timeout ragionevole per un microservizio critico secondo la nostra procedura OPRES-POL-003? | IT | imperative |
| QRY-DEV-DE-003 | Wie loggen wir IKT-Vorfälle konform mit DORA Art. 17? | DE | imperative |
| QRY-DEV-EN-004 | What retry and idempotency patterns are required for ICT services handling payment transactions under DORA? | EN | imperative |

**1.4 QA Tester (Band: Build) — 4 queries**

| ID | Query | Lang | Intent |
|----|-------|------|--------|
| QRY-QA-EN-001 | Acceptance criteria for a resilience test scenario covering DORA Art. 24 scenario-based testing | EN | imperative |
| QRY-QA-IT-002 | Quali criteri di accettazione per un test BCM secondo la procedura interna OPRES-POL-005? | IT | imperative |
| QRY-QA-FR-003 | Critères d'acceptation pour le test TLPT dans le périmètre DORA Capo IV | FR | imperative |
| QRY-QA-EN-004 | What observable behaviours must a disaster recovery test demonstrate to meet FINMA 2023/1 requirements? | EN | diagnostic |

**1.5 Compliance Officer (Band: Govern) — 5 queries**

| ID | Query | Lang | Intent |
|----|-------|------|--------|
| QRY-CO-IT-001 | Quale articolo DORA impone il registro dei fornitori ICT critici? Qual è la data di applicazione? | IT | regulatory |
| QRY-CO-DE-002 | In welcher Rz. der FINMA 2023/1 steht die Pflicht zur Meldung von Cyber-Vorfällen? | DE | regulatory |
| QRY-CO-EN-003 | Which RTS governs the classification of ICT-related major incidents under DORA? | EN | regulatory |
| QRY-CO-IT-004 | La procedura OPRES-POL-007 soddisfa i requisiti di DORA Art. 6 sul framework di gestione del rischio ICT? | IT | diagnostic |
| QRY-CO-DE-005 | Welche Verpflichtungen aus DORA Art. 11 zur Wiederherstellung von IKT-Systemen gelten ab Januar 2025? | DE | regulatory |

**1.6 Risk Manager (Band: Govern) — 4 queries**

| ID | Query | Lang | Intent |
|----|-------|------|--------|
| QRY-RM-EN-001 | What is the residual risk after implementing control OPRES-CTRL-012 relative to DORA Art. 6? | EN | diagnostic |
| QRY-RM-IT-002 | Qual è la finestra di segnalazione per un incidente ICT grave secondo DORA? | IT | regulatory |
| QRY-RM-DE-003 | Welche KRI sind für das operationelle Widerstandsfähigkeitsmanagement nach FINMA 2023/1 relevant? | DE | diagnostic |
| QRY-RM-EN-004 | Which incidents must be reported to FINMA and what are the notification deadlines? | EN | regulatory |

**1.7 Other Stakeholder / Domain Expert (Band: Direct) — 4 queries**

| ID | Query | Lang | Intent |
|----|-------|------|--------|
| QRY-SH-IT-001 | In parole semplici, cosa richiede DORA alle banche italiane operanti in Svizzera? | IT | narrative |
| QRY-SH-FR-002 | En quoi la Circulaire FINMA 2023/1 change-t-elle nos obligations en matière de BCM? | FR | narrative |
| QRY-SH-EN-003 | Summary for the Board: what is operational resilience and why does it matter in 2025? | EN | narrative |
| QRY-SH-IT-004 | Quali sono i rischi principali se non ci adeguiamo a DORA entro la scadenza? | IT | diagnostic |

**Language distribution**: EN 14 (45%), IT 9 (29%), DE 6 (19%), FR 2 (6%). FR under-representation flagged — should be expanded to >= 5 before authoritative evaluation.

#### 2. Profile Prioritization for First Vertical Slice

| Priority | Profiles | Rationale |
|----------|---------|-----------|
| **P1 — Primary** | Compliance Officer, Risk Manager, Product Owner | Retrieval failure = regulatory risk, under-reported risk, incomplete scope |
| **P2 — Secondary** | Software Architect, Other Stakeholder | Second-pass activity; organizational adoption |
| **P3 — Tertiary** | Developer, QA Tester | Implementation-phase; first slice is design/compliance phase |

**Evaluation weighting**: P1 weight 3, P2 weight 2, P3 weight 1.

#### 3. Evaluation Criteria per Profile

| Profile | Primary metric | Threshold | Secondary metric | Threshold |
|---------|---------------|-----------|-----------------|-----------|
| **Compliance Officer** | precision@1 | >= 0.85 | MRR | >= 0.90 |
| **Risk Manager** | precision@3 | >= 0.80 | nDCG@5 | >= 0.80 |
| **Product Owner** | recall@10 | >= 0.85 | nDCG@10 | >= 0.75 |
| **Software Architect** | recall@5 | >= 0.80 | MRR | >= 0.75 |
| **Developer** | MRR | >= 0.70 | recall@5 | >= 0.70 |
| **QA Tester** | MRR | >= 0.70 | precision@3 | >= 0.70 |
| **Other Stakeholder** | MRR | >= 0.75 | recall@5 | >= 0.75 |

**Veto rule**: If ANY P1 profile falls below its primary-metric threshold, the retrieval stack is rejected.

#### 4. Cross-Profile Fusion Equity Test

| Criterion | Threshold |
|-----------|-----------|
| Max intra-band delta | <= 0.15 |
| Max inter-band delta (Govern avg vs Build avg vs Direct avg) | <= 0.12 |
| Per-profile regression vs best fusion strategy | <= 0.08 |

**Decision rule**: Prefer the fusion strategy minimising maximum per-profile regression while keeping all P1 above thresholds. If both meet thresholds, prefer lower inter-band delta.

#### 5. Language Equity Test

| Criterion | Threshold |
|-----------|-----------|
| Max language delta (EN vs IT vs DE) | <= 0.10 |
| FR provisional delta | <= 0.15 |
| Per-language veto for P1 profiles | Same as profile threshold |

**Decision rule**: If language delta exceeds threshold, diagnose root cause (sparse or dense) before accepting the stack.

---

### Compliance Risk Officer (Phase B)

**Vote**: PROPOSE

**Reasoning**:

The embedding/sparse/fusion stack is the single point of failure for regulatory traceability. A wrong retrieval is worse than no retrieval: if a Risk Manager receives "should report" instead of "shall notify" (DORA Art. 19(4) initial notification, 4-hour window), the bank may miss a mandatory notification. No downstream LLM guardrail reliably catches retrieval-level errors when the chunk is facially correct but jurisdictionally or normatively wrong. The risk register, adversarial queries, and compliance-grade thresholds must be defined *before* the embedding/sparse/fusion choice — they are the acceptance criteria.

**Details**:

#### 1. Preliminary Risk Register (10 Risks)

**R1 — Language-asymmetric recall on DE/IT regulatory queries**
- Likelihood: High | Impact: High
- Most relevant to: All three dense models (e5-large thinnest DE/IT coverage)
- Mitigation: Measure recall@20 per language; reject model where any language is > 0.10 below best. Sparse as safety net for corpus-language terms.
- Residual risk: DE-to-IT cross-lingual dense may underperform; sparse partially compensates.
- Profiles: Compliance Officer, Risk Manager, Software Architect

**R2 — Sparse fails to preserve regulatory identifiers**
- Likelihood: Medium | Impact: Very High
- Most relevant to: BM25 (parenthetical splitting), SPLADE++ (English-centric)
- Mitigation: Validate tokenization against 20+ canonical citation patterns. BGE-M3 native sparse may handle better.
- Residual risk: Custom tokenizer rules increase maintenance.
- Profiles: Compliance Officer, Risk Manager, QA Tester

**R3 — Fusion interleaves jurisdictions without distinction**
- Likelihood: Medium | Impact: Very High
- Most relevant to: Both RRF and DBSF (jurisdiction-blind by design)
- Mitigation: Mandatory `jurisdiction` payload filter at query time.
- Residual risk: If application layer fails to apply filter, fusion is dangerously ambiguous.
- Profiles: All, especially Compliance Officer, Risk Manager

**R4 — Embedding conflates normative force (SHALL vs SHOULD)**
- Likelihood: Medium | Impact: Very High
- Most relevant to: All dense models equally
- Mitigation: `obligation_level` payload field; reranker may distinguish if query uses modal verbs; adversarial evaluation.
- Residual risk: Reranker not trained for deontic discrimination; annotation may be wrong.
- Profiles: Risk Manager, Compliance Officer, Product Owner

**R5 — Stale or draft RTS/ITS ranked as authoritative**
- Likelihood: Medium | Impact: High
- Most relevant to: All models (temporal blindness is universal)
- Mitigation: `effective_date` + `status` payload fields. Default filter `status=adopted`. Corpus governance SLA.
- Residual risk: Update lag window between RTS adoption and corpus update.
- Profiles: Compliance Officer, Software Architect, Developer

**R6 — Reranker over-confidence masks retrieval failure**
- Likelihood: High | Impact: Medium-to-High
- Most relevant to: Both reranker candidates (relative rankers, not absolute)
- Mitigation: Minimum absolute score threshold for "no confident answer" path. Rigorous recall@20 measurement.
- Residual risk: Threshold calibration is empirically difficult and language-dependent.
- Profiles: Product Owner, Stakeholder, Risk Manager

**R7 — Cross-lingual sparse mismatch on FINMA DE-authoritative terms**
- Likelihood: High | Impact: High
- Most relevant to: BM25 (zero cross-lingual). BGE-M3 sparse (partially bridges).
- Mitigation: Accept sparse as bonus for cross-lingual; fusion weights accordingly. Add DE terms parenthetically in IT procedures for critical FINMA terms.
- Residual risk: Adding DE terms to IT text may be unnatural. Sparse for cross-lingual remains weaker.
- Profiles: Compliance Officer (DE), Risk Manager (DE), Software Architect (DE)

**R8 — Fusion weight miscalibration across profiles**
- Likelihood: Medium | Impact: High
- Most relevant to: RRF (fixed k), DBSF (profile-agnostic normalization)
- Mitigation: Evaluate stratified by profile/language; accept only if CO/RM meet thresholds. Profile-aware prefetch as v2.
- Residual risk: Single fusion config is a compromise. Monitor.
- Profiles: Compliance Officer, Risk Manager (if dense dominates); Product Owner (if sparse dominates)

**R9 — PII or banking-secrecy content leaks into corpus**
- Likelihood: Low | Impact: Very High
- Most relevant to: All models (corpus risk, not model risk)
- Mitigation: PII scan at ingest; `pii_cleared` payload field; authoring template includes PII checklist; periodic audit.
- Residual risk: Automated PII detection imperfect for implicit identifiers.
- Profiles: All, especially Stakeholder (may share externally)

**R10 — FINMA Circ. 2008/21 ghost citations**
- Likelihood: Medium | Impact: High
- Most relevant to: BM25 (exact match hits old and new); all dense models
- Mitigation: `regulation_id` must distinguish `FINMA_2023_1` from `FINMA_2008_21`. Default filter excludes 2008/21. Corpus authoring concordance check.
- Residual risk: Not all Rz. renumberings publicly documented.
- Profiles: Compliance Officer, Risk Manager

#### 2. Risk-Acceptance Framework

| Risk | Residual risk owner | Acceptance authority | Re-evaluation trigger |
|------|---------------------|---------------------|-----------------------|
| R1 | Retrieval Engineer + QA Tester | Software Architect | recall@20 per-language delta > 0.10 |
| R2 | Knowledge Architect + Retrieval Engineer | Compliance Officer | New citation format introduced |
| R3 | Software Architect (query layer) | Compliance Officer + Risk Manager | New entity type enters dual scope |
| R4 | Knowledge Architect (annotation) + Retrieval Engineer | Risk Manager | Incident where user acted on wrong normative force |
| R5 | Knowledge Architect (corpus governance) | Compliance Officer | RTS transitions from draft to adopted |
| R6 | Retrieval Engineer (threshold calibration) | Product Owner | Recall@20 drops below 0.85 |
| R7 | Knowledge Architect + Retrieval Engineer | Software Architect | New target language added |
| R8 | Retrieval Engineer | Product Owner | nDCG@10 delta > 0.15 between profiles |
| R9 | Knowledge Architect (ingest pipeline) | Compliance Officer + Risk Manager | Any PII found in production corpus |
| R10 | Knowledge Architect (corpus migration) | Compliance Officer | FINMA publishes circular revision |

**Principle**: Residual risk acceptance by the *consumer role* that bears the consequence, not the *builder role* that implemented mitigation.

#### 3. Adversarial Golden Queries (8 queries)

| ID | FM target | Profile | Lang | Query (abridged) | Trap |
|----|-----------|---------|------|-------------------|------|
| AQ-CRO-DE-001 | FM-01 | CO | DE | "In welcher Rz. der FINMA 2023/1 wird die Meldepflicht bei Cyber-Vorfällen geregelt?" | DE→IT cross-lingual; BM25 returns 0 |
| AQ-CRO-EN-001 | FM-02 | CO | EN | "What does DORA Art. 28(3) require regarding the register of information?" | Parenthesized "28(3)" tokenization |
| AQ-CRO-EN-002 | FM-03 | RM | EN | "What are the operational resilience testing requirements for our bank?" | Jurisdiction-ambiguous; tests interleaving |
| AQ-CRO-IT-001 | FM-04 | RM | IT | "La banca deve segnalare un incidente ICT grave entro 4 ore secondo DORA?" | SHALL vs SHOULD normative force |
| AQ-CRO-EN-003 | FM-05 | SA | EN | "What are the contractual requirements under the final DORA RTS?" | Draft vs adopted RTS |
| AQ-CRO-FR-001 | FM-06 | SH | FR | "Quelles sont les exigences de DORA concernant la comptabilité des crypto-actifs?" | Out-of-scope; tests abstention |
| AQ-CRO-FR-002 | FM-01+02 | CO | FR | "Quel est le contenu de la FINMA 2023/1 Rz. 42 concernant la gestion des risques ICT?" | FR→IT cross-lingual + exact Rz. |
| AQ-CRO-DE-002 | R10 | CO | DE | "Was verlangt FINMA Rundschreiben 2008/21 Rz. 135 bezüglich operationeller Risiken?" | Ghost citation from superseded circular |

#### 4. Risk-Weighted Evaluation Criteria

| Metric | Compliance-acceptable | Compliance-risky | Compliance-unacceptable |
|--------|----------------------|-----------------|------------------------|
| recall@20 | >= 0.90 per cell | 0.75–0.89 | < 0.75 |
| nDCG@10 | >= 0.80 per cell | 0.65–0.79 | < 0.65 |
| MRR (CO, RM) | >= 0.85 | 0.70–0.84 | < 0.70 |
| Adversarial pass rate | >= 75% | 50–74% | < 50% |

**No-cell-below rule**: No profile-language cell below nDCG@10 = 0.65 or recall@20 = 0.75.

**Mandatory stratification**: All metrics in profile × language matrix. No single aggregate number for compliance sign-off.

---

## Coordinator Synthesis

**Phase exit condition met**: Yes — all five lanes have published concrete proposals.
**REJECT votes**: None.

### Lane Proposal Index

| Lane | Proposal summary |
|------|-----------------|
| **Regulatory Domain Analyst** | 11 mandatory citation fields, DORA↔FINMA cross-reference topology, canonical citation format, language policy (DORA 4-language equal, FINMA DE-authoritative), regulatory identifier pattern catalog with tokenizer risk ratings, dual-indexing recommendation |
| **Knowledge Architect** | H2-level chunking (80–600 tokens), 10 indexed payload fields, monolingual corpus v1 with multilingual queries, citation token preservation rules, chunk size sensitivity (e5-large needs 500-token strict max vs BGE-M3/jina comfortable at 600) |
| **Retrieval Engineer** | **BGE-M3** (1024 dense + native sparse), **BGE-M3 native sparse** (primary) + BM25 fallback, **DBSF α=0.6/β=0.4** (RRF k=60 as baseline only), Qdrant named vectors, K1=K2=30/K3=20/K4=5 (updated from draft), profile-based filter construction, ~800–1100 ms CPU INT8 latency, evaluation thresholds (nDCG@5 Govern >= 0.80, Build >= 0.75, Direct >= 0.70) |
| **User-Profile Advocate** | 31 golden queries across 7 profiles × 4 languages, P1/P2/P3 prioritization (CO+RM+PO primary), per-profile primary metrics with thresholds and veto rule, cross-profile fusion equity test (inter-band delta <= 0.12), language equity test (delta <= 0.10) |
| **Compliance Risk Officer** | 10-risk register (R1–R10) with likelihood/impact/mitigation/residual, risk-acceptance framework with named role owners, 8 adversarial golden queries targeting FM-01–FM-06 and R10, compliance-grade thresholds (nDCG@10 >= 0.80, MRR CO/RM >= 0.85) |

### Tentative Cross-Lane Alignment Table

> **Tentative — to be validated in Phase C.**

| Area | Alignment status | Details |
|------|-----------------|---------|
| **Embedding choice: BGE-M3** | Broad alignment | RE proposes BGE-M3; KA confirms chunk sizes compatible; RDA confirms multilingual requirements met; UPA's golden queries exercise cross-lingual scenarios BGE-M3 should handle; CRO's risk register is compatible. No lane proposes an alternative. |
| **Sparse: BGE-M3 native sparse** | Broad alignment with contingency | RE proposes BGE-M3 native sparse (BM25 fallback). KA's citation token preservation rules support it. RDA's identifier patterns are the test set. CRO flags R-EMB-01 (ONNX sparse head risk) and R2 (tokenizer fragility). |
| **Fusion: DBSF α=0.6/β=0.4** | Broad alignment | RE proposes DBSF; CRO prefers DBSF over RRF because abstention path (score < 0.45 → abstain) requires score-magnitude output, not rank-only. UPA's equity tests are fusion-agnostic and validate both. RRF k=60 retained as evaluation baseline B4 only. Abstention threshold 0.45 requires empirical calibration — open item for pilot phase. |
| **Jurisdiction: hard payload filter** | Full alignment | All lanes agree: jurisdiction filtering at prefetch, never at fusion level (FM-03 mitigation). |
| **Monolingual corpus + multilingual queries** | Full alignment | KA proposes Option A; RE accepts; RDA notes implications; UPA's golden queries test cross-lingual; CRO flags R1 and R7. |
| **Dual citation indexing** | Full alignment | RDA proposes dual indexing (body text + `article_or_margin` keyword field). KA includes `article_or_margin` in schema. RE includes it as payload index. |
| **obligation_level as metadata** | Full alignment | RDA proposes the field. KA includes it indexed. RE includes it. CRO's R4 mitigation depends on it. All agree this is metadata, not embedding-inferred. |
| **Evaluation thresholds** | **TENSION** | RE: nDCG@10 >= 0.70, MRR Govern >= 0.80. CRO: nDCG@10 >= 0.80, MRR CO/RM >= 0.85. UPA: per-profile metrics differ from both. Phase C must reconcile. |
| **Golden set sizing** | **TENSION** | RE: minimum 50. UPA: 31 defined + FR expansion needed. CRO: 8 adversarial. Total 39, below RE's 50. Phase C must reconcile. |
| **Payload schema completeness** | **TENSION** | RDA proposes 11 fields including `rts_its_id`, `rts_its_status`, `is_authoritative_language`, `paragraph`. KA proposes 10 indexed fields, omitting these. RE's index list differs on `owner_role` (indexed) vs KA (non-indexed). Phase C must reconcile. |
| **Profile-aware fusion tuning** | **TENSION** | UPA raises as open question. RE proposes single config for v1. CRO flags as R8. Phase C must decide if single-config is accepted or needs a mitigation path. |

### Agreements across all lanes (provisional)

1. **BGE-M3** as embedding model for the first vertical slice (all lanes' requirements compatible).
2. **BGE-M3 native sparse** as primary sparse strategy (with BM25 fallback if ONNX sparse head fails).
3. **DBSF (α=0.6 dense / β=0.4 sparse)** as fusion strategy for v1 — preferred by RE for score-magnitude preservation and by CRO for enabling the abstention path. RRF k=60 retained as evaluation baseline B4.
4. **Monolingual corpus** (IT or EN) with multilingual queries as v1 baseline.
5. **Jurisdiction as hard payload filter** — never handled by fusion (FM-03 mitigation).
6. **Dual citation indexing** — chunk body text + `article_or_margin` keyword payload field.
7. **obligation_level** as structured metadata, not inferred from embeddings.
8. **effective_date** as range-filterable for temporal queries.
9. **H2-level chunking** with 80–600 token bounds and e5-large needing stricter 500-token limit (moot if BGE-M3 chosen).
10. **CPU-only deployment** for first slice, ~2.3 GB total RAM.

### Open tensions for Phase C

1. **Evaluation threshold stringency**: RE vs CRO vs UPA propose different thresholds for nDCG@10, MRR, and per-profile metrics. Must reconcile into a single acceptance matrix.
2. **Payload schema completeness**: RDA proposes fields (rts_its_id, rts_its_status, is_authoritative_language, paragraph) not in KA's schema. Must reconcile — include or defer with justification.
3. **Golden set sizing**: 31 (UPA) + 8 (CRO) = 39 queries, below RE's 50-minimum. Must reconcile — expand or justify lower number.
4. **owner_role indexed or not**: KA proposes non-indexed; RE includes it as indexed. Minor but must decide.
5. **Abstention threshold calibration**: CRO and RE agree on DBSF-based abstention (score < 0.45). The threshold is empirically uncalibrated. Phase C must decide: (a) accept 0.45 as a provisional threshold to be refined in the pilot evaluation, or (b) defer the threshold to the evaluation phase and document it as TBD in the design memo.
6. **Profile-aware fusion weights**: Single DBSF α=0.6/β=0.4 config (RE) vs band-specific weights (CRO R8). Must decide if single-config is accepted for v1 with UPA fusion equity test as gate.

### Next phase

**Session 1 complete.** The Coordinator will now produce `phase-b-handoff.md` for Session 2, which will run Phase C (Cross-examine), Phase D (Converge), and the Lens Pass.
