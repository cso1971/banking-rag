# Round 2 — Phase B (Propose) — Architettura di riferimento RAG operational-resilience-assistant DORA × FINMA 2023/1

## Phase Announcement

**Round 2 — Phase B (Propose)**
Scope: Each agent proposes an approach strictly inside their own lane. No critique of other lanes.
Votes allowed: PROPOSE, ABSTAIN, REJECT
Exit condition: All lanes have at least one concrete proposal.

---

## Responses

### Regulatory Domain Analyst (Phase B)

**Vote**: PROPOSE

**Reasoning**: Defines the regulatory-domain scaffolding that every other lane depends on: what metadata travels with a compliance-relevant chunk, how regulatory sources are cited, how cross-references are structured, and how temporal and linguistic authority are expressed.

**Details**:

Seven deliverables proposed:

**D1 — Authoritative Reference Schema**: 14 mandatory fields for regulatory provenance, including `regulation_id` (string list, canonical slugs: `DORA`, `FINMA-2023-1`, `DORA-RTS-incident-classification`, etc.), `article_or_margin` (structured parseable tokens), `language`, `authoritative_language` (per regulation: `"de"` for FINMA, `"mul"` for DORA), `is_authoritative_language` (derived boolean), `version`, `effective_date`, `expiry_date`, `obligation_level`, `authority_level`, `jurisdiction`, `rts_its_status`, `rts_its_celex`.

**D2 — Cross-Reference Topology**: Structured pillar-level mapping between DORA (5 pillars) and FINMA 2023/1 (8 thematic blocks). Classified as overlap (ICT risk, incident management, third-party risk), DORA-specific gap (TLPT Art. 26-27), FINMA-specific gap (critical data Rz. 81-95, BCM as standalone), and divergence (incident reporting timelines, outsourcing scope). Entity-driven scoping matrix for Swiss-domestic, Swiss+EU branch, EU+Swiss ops, and critical ICT TPP scenarios.

**D3 — Canonical Citation Format**: Grammar-validated citation strings. DORA: `DORA Art. 8(3)(b)`, `DORA Capo II`, `DORA Cons. 25`. RTS/ITS: `DORA RTS ICT-risk-management (C(2024)1502)`. FINMA: `FINMA 2023/1 Rz. 42.1`, `FINMA 2023/1, IKT-Risikomanagement`. Internal: `OPRES-POL-001 SS3.2`. BNF-style parsing grammar provided for ingestion-time validation.

**D4 — Language Policy**: DORA equally authentic in all 24 EU languages (working set: EN/IT/DE/FR). FINMA 2023/1 DE-authoritative. Monolingual EN corpus with `authoritative_language` metadata and disclaimer mechanism when `is_authoritative_language: false`. Regulatory citation tokens are language-neutral by design.

**D5 — RTS/ITS Lifecycle Model**: Six states: `draft`, `adopted`, `applicable`, `amended`, `superseded`, `withdrawn`. `rts_its_status` payload field; default retrieval excludes `draft`/`superseded`/`withdrawn`. Transition rules for adoption and supersession with `cross_refs` edges.

**D6 — Obligation-Level Classification**: Seven-value enum: `shall`, `shall_not`, `should`, `should_not`, `may`, `narrative`, `definition`. Cross-framework calibration table mapping DORA EN, FINMA DE, IT, and FR normative verbs to the enum. Critical calibration risk: FINMA "sollte" sometimes means near-mandatory.

**D7 — Temporal Default**: "Current" = `effective_date <= today AND (expiry_date IS NULL OR expiry_date > today)`, excluding draft/superseded/withdrawn RTS. "As-of-date T" substitutes T for today. Edge cases addressed: no `effective_date` (rejected at ingestion), multiple versions in force (resolved via `expiry_date`), adopted-but-not-yet-applicable RTS ("include upcoming" toggle).

---

### Knowledge Architect (Phase B)

**Vote**: PROPOSE

**Reasoning**: Designs the complete corpus and payload model: markdown template, chunk boundaries, 21-field payload schema, cross-reference model, UUIDv5 deterministic IDs, two-dimensional versioning, and language policy.

**Details**:

**D1 — Procedure Markdown Template**: YAML frontmatter (procedure_id, title, owner_role, effective_date, version, language, jurisdiction, authority_level, regulation_refs, audience, supersedes) + H1 title + optional abstract (max 200 words, not chunked) + H2 sections (each = 1 chunk) with mandatory **TL;DR** line + optional H3 (folds into H2) + mandatory footer metadata block per H2 (Audience, ObligationLevel, AuthorityLevel, RegulationRefs, EffectiveDate, Version, Language, CrossRefs). Concrete example provided for ICT Third-Party Risk Management Procedure.

**D2 — Chunk Boundary Rules**: H2 = 1 chunk; H3 folds into parent; H4 forbidden (use bullets). Token bounds: min 100, max 800, sweet spot 250-500. Tables stay in parent H2 (split if > 600 tokens). Control matrices get dedicated H2 with `narrative` obligation level. Abstract/H1 not indexed. Self-containment rule enforced.

**D3 — Full Payload Schema**: 21 fields, 12 indexed:

| # | Field | Filterable | Index Type |
|---|-------|------------|------------|
| 1 | `procedure_id` | Yes | keyword |
| 2 | `title` | No | — |
| 3 | `doc_title` | No | — |
| 4 | `jurisdiction` | Yes | keyword |
| 5 | `authority_level` | Yes | keyword |
| 6 | `regulation_id` | Yes | keyword |
| 7 | `article_or_margin` | Yes | keyword |
| 8 | `effective_date` | Yes | datetime (range) |
| 9 | `version` | Yes | keyword |
| 10 | `language` | Yes | keyword |
| 11 | `audience` | Yes | keyword (multi-value) |
| 12 | `owner_role` | Yes | keyword |
| 13 | `obligation_level` | Yes | keyword |
| 14 | `cross_refs` | No | — |
| 15 | `source_file` | No | — |
| 16 | `heading_path` | No | — |
| 17 | `content_hash` | No | — |
| 18 | `ingested_at` | No | — |
| 19 | `supersedes` | No | — |
| 20 | `superseded_by` | No | — |
| 21 | `chunk_index` | No | — |

Plus `superseded_at` (datetime, indexed) for efficient temporal queries → 12 indexed fields total.

**D4 — Cross-Reference Model**: Dual mechanism — soft cites (inline text) + explicit `cross_refs` (structured array in payload). Edge structure: `{ target_type, target_id, relation, target_label }`. Seven relation types: `implements`, `derives_from`, `depends_on`, `referenced_by`, `supersedes`, `superseded_by`, `related_to`. Footer syntax: `implements::regulation::DORA Art. 28`. Edges in payload (not separate collection) — sufficient for v1 corpus size. Single-hop traversal at retrieval (post-retrieval enrichment); multi-hop deferred.

**D5 — Deterministic ID Scheme**: UUIDv5 with project-specific namespace UUID. Seed: `procedure_id + "::" + heading_path_normalized + "::" + language + "::" + version`. Section numbers stripped from heading (`/^\d+(\.\d+)*\.?\s+/`). Properties: idempotent, version-aware, language-aware, heading-rename-sensitive (intentional).

**D6 — Versioning Strategy**: Two-dimensional (procedure version + regulation version). `supersedes`/`superseded_by`/`superseded_at` edges. Default temporal filter: `effective_date <= NOW AND superseded_at IS NULL`. As-of-date T: `effective_date <= T AND (superseded_at IS NULL OR superseded_at > T)`.

**D7 — Language Policy**: Monolingual EN for v1. `language` field present on every chunk (set to `en`). Future translation path: separate files with same `procedure_id` but different `language`; UUIDv5 seed includes language → distinct IDs. Regulatory text language awareness via inline annotations.

---

### Retrieval Engineer (Phase B)

**Vote**: PROPOSE

**Reasoning**: Three properties drive every decision: compliance-critical ranking (recall@k paramount), monolingual-corpus + multilingual-query asymmetry, and small-corpus filter-starvation risk.

**Details**:

**D1 — Embedding Model: BGE-M3** (BAAI/bge-m3). 1024-dim dense + native sparse + optional ColBERT. ~568M params, MIT licence, ~1.1 GB RAM (FP16). ONNX-exportable. MIRACL avg ~63-66 nDCG@10. Only candidate producing dense + sparse from single model/tokenizer. Trade-offs: ~10-15% larger on disk than e5-large alone; sparse vectors are wider than BM25. ColBERT deferred to v2.

**D2 — Sparse Strategy: BGE-M3 native sparse** (primary) with BM25 as evaluation-only comparator. Key justification: monolingual EN corpus + multilingual queries means BM25 (language-specific tokens) produces zero overlap for DE/IT/FR queries, while BGE-M3 learned sparse maps cross-lingual subwords. BM25 baseline for EN-EN validation.

**D3 — Fusion: RRF** with k=60 as default; DBSF as upgrade path. RRF chosen for auditability, predictability, and stability on small corpus. DBSF upgrade if per-language evaluation shows systematic dense-sparse score distribution mismatch.

**D4 — Reranker: bge-reranker-v2-m3**. ~568M params, ~1.1 GB RAM, MIT licence. CPU latency ~200-350ms for 30 pairs (int8: ~150-200ms). Top-k parameters: K1=K2=100 (prefetch), K3=30 (post-fusion), K4=5 (Govern) / 10 (Build/Direct). Confidence threshold: T=0.40 (Govern) / T=0.30 (Build/Direct). Mandatory gate: reranker must improve nDCG@10 by ≥3pp over baseline.

**D5 — Qdrant Collection Layout**: Collection `compliance_rag` with alias `compliance_rag_v1`. Named vectors: `dense` (1024, Cosine) + `sparse` (variable, Dot product, IDF modifier). int8 scalar quantization. 11 payload indexes matching KA's schema. Two-stage prefetch with filter-starvation fallback (relaxed filters if < 5 results).

**D6 — Query Flow Per Profile**: Detailed filter construction for all 7 profiles. `obligation_level` and `audience` as `should` (soft boost), `jurisdiction` and `effective_date` as `must` (hard). Post-retrieval supersession check. Concrete Qdrant query example provided for Compliance Officer DE query.

**D7 — Evaluation Plan**: Metrics: recall@20, nDCG@10, MRR, Abstention F1. Golden set: 56 queries (7 profiles × 8 each), 37.5% EN / 25% IT / 21.4% DE / 16.1% FR. 16.1% adversarial. Thresholds: recall@20 ≥ 0.85 (overall), ≥ 0.90 (Govern); nDCG@10 ≥ 0.75 (overall), ≥ 0.60 (per-cell floor); MRR ≥ 0.80 (Govern); Abstention F1 ≥ 0.80. Bootstrap CI for significance. Total latency estimate (CPU): ~230-400ms. RAM budget: ~1.3-2.3 GB.

---

### User-Profile Advocate (Phase B)

**Vote**: PROPOSE

**Reasoning**: Translates the seven-profile analysis into a concrete, testable golden-query matrix with 35 canonical queries (5 per profile), 8 adversarial (22.9%). Every profile has ≥1 non-English query. Matrix grounded in canonical citation formats, payload schema, and profile vocabulary.

**Details**:

**35 canonical queries** across 7 profiles × 5 queries each:
- Product Owner: 2 IT, 1 EN, 1 DE, 1 FR. 2 adversarial (FM-09 temporal, FM-07 scope creep).
- Software Architect: 1 EN, 1 DE, 1 IT, 1 EN, 1 EN (adversarial FM-01 SHALL/SHOULD).
- Developer: 2 EN, 1 IT, 1 DE, 1 EN (adversarial FM-07 GDPR/DORA scope creep).
- QA Tester: 2 EN, 1 IT, 1 FR, 1 EN (adversarial FM-07 TLPT scope creep).
- Compliance Officer: 1 IT, 1 DE, 1 EN, 1 IT, 1 DE (adversarial FM-09 superseded margin).
- Risk Manager: 1 EN, 1 IT, 1 DE, 1 EN, 1 EN (adversarial FM-01 minor incidents).
- Other Stakeholder: 1 IT, 1 FR, 1 EN, 1 IT, 1 EN (adversarial FM-05 FINMA scope).

**Language distribution**: EN 54.3%, IT 22.9%, DE 17.1%, FR 8.6% (FR gap flagged — needs ≥20% in v2).

**Per-profile evaluation criteria**: Tier 1 (CO, RM) recall@5 ≥ 0.90, MRR ≥ 0.80-0.85. Tier 2 (PO, SA) nDCG@10 ≥ 0.75. Tier 3 (Dev, QA, Stk) recall@5 ≥ 0.80, nDCG ≥ 0.70.

**Cross-profile reusability**: 6 clusters identified where different profiles should retrieve overlapping chunks (XREF-01 through XREF-06), validating multi-audience chunk design.

**"I don't know" per-profile consequences**: False positive severity mapped — Critical for CO/RM, High for PO/SA/Stk, Medium for Dev/QA. Design implication: retrieval contract must expose reranker scores with per-band thresholds.

**Obligation-level sensitivity matrix**: Maximum for CO/RM; High for SA/PO; Medium for Dev/QA; Low-Medium for Stk.

---

### Compliance Risk Officer (Phase B)

**Vote**: PROPOSE

**Reasoning**: Delivers a 14-risk register mapped to Phase A failure modes, plus "I don't know" behavior specification, audit trail requirements, and 4 out-of-scope risks from LLM exclusion.

**Details**:

**14-risk register** (summary):

| ID | Name | FM | L | I | Accepted? |
|----|------|----|---|---|-----------|
| R01 | Normative verb distortion | FM-01 | H | C | Mitigate further |
| R02 | Draft RTS cited as adopted | FM-02 | M | H | Mitigate further |
| R03 | Superseded FINMA margin | FM-03 | M | H | Mitigate further |
| R04 | Jurisdictional confusion | FM-04 | H | C | Mitigate further |
| R05 | Stale effective date | FM-05 | M | H | Accept (v1) |
| R06 | Sparse-recall failure (non-EN) | FM-06 | H | H | Accept (v1) |
| R07 | PII / banking secrecy | FM-07 | M | C | Mitigate further |
| R08 | Dangling cross-reference | FM-08 | M | H | Mitigate further |
| R09 | Obligation-level mismatch | FM-09 | H | H | Accept |
| R10 | False confidence (out-of-scope) | FM-10 | H | C | Mitigate further |
| R11 | Audience-inappropriate surfacing | FM-11 | M | M | Accept |
| R12 | Heading-rename ID collision | FM-12 | M | M | Accept |
| R13 | Reranker normative-force blindness | FM-13 | H | H | Mitigate further |
| R14 | Incomplete pillar coverage | FM-04 | H | H | Accept (v1) |

4 Critical risks (R01, R04, R07, R10) require mandatory mitigation.

**"I don't know" specification**: 5 abstention triggers (out-of-scope regulation, low retrieval confidence, empty post-filter results, conflicting obligations, corpus gap/placeholder). Abstention response must include explicit statement, reason category, scope boundary, referral, and no partial answer. Per-profile consequences: false silence always safer than false confidence for Govern band.

**Audit trail**: 7 query-side fields, 6 retrieval-side fields, 4 future answer-side fields (for LLM integration). Retention: 10 years (Swiss banking). Append-only, structured JSON.

**Out-of-scope risks** (LLM excluded): OOS-R1 (LLM hallucination on normative verbs), OOS-R2 (LLM fabrication of citations), OOS-R3 (LLM language mismatch in translation), OOS-R4 (absence of answer-level disclaimer). All documented with handoff requirements for future council.

---

## Coordinator Synthesis

**Phase exit condition met**: Yes — all five lanes have published concrete proposals.

### Lane Proposal Index

| Lane | Core proposal | Key trade-off |
|------|--------------|---------------|
| **Regulatory Domain Analyst** | 14-field reference schema + canonical citation grammar + 7-value obligation enum + RTS lifecycle model + temporal default | Monolingual EN corpus requires `authoritative_language` disclaimer for FINMA DE-authoritative content |
| **Knowledge Architect** | H2-level chunking (100-800 tokens) + 21-field payload (12 indexed) + dual cross-ref (inline + structured) + UUIDv5 + two-dimensional versioning | Rigid H2 boundary limits author freedom; heading renames break identity |
| **Retrieval Engineer** | BGE-M3 (dense + native sparse) + RRF k=60 + bge-reranker-v2-m3 + profile-specific filters + K4=5/10 + confidence threshold | BGE-M3 native sparse may underperform BM25 on EN-EN; CPU reranker ~200-350ms is tight |
| **User-Profile Advocate** | 35 golden queries (5/profile, 22.9% adversarial) + per-profile eval criteria + cross-profile reuse clusters + obligation-sensitivity matrix | FR coverage at 8.6% below 20% target; expansion needed |
| **Compliance Risk Officer** | 14-risk register (4 Critical) + "I don't know" spec + audit trail + 4 OOS risks | Residual risks R06 and R14 accepted for v1 with monitoring |

### Cross-Lane Alignment (Coordinator analysis — to be validated in Phase C)

| Tension | Resolution (proposed) |
|---------|----------------------|
| RDA proposed `authoritative_language`, `rts_its_status`, `rts_its_celex` not in KA schema | Add `authoritative_language` (keyword, indexed), `rts_its_status` (keyword, indexed), `rts_its_celex` (string, not indexed) to KA schema → 14 indexed fields total |
| KA has `superseded_at` field; RDA proposed `expiry_date` | Both serve temporal gating. Adopt `superseded_at` per KA; add `expiry_date` per RDA for regulatory text chunks → both in payload, `superseded_at` indexed |
| UPA proposed 35 golden queries; RE proposed 56 | 35 is v1 seed. RE's 56-query structure (8/profile) is the v2 target. Adopt RE's profile × language matrix framework. |
| CRO R06 (sparse-recall failure) vs RE choice of BGE-M3 native sparse | BGE-M3 native sparse is multilingual (better than BM25 for cross-lingual). Accept residual risk with mandatory per-language stratified evaluation. |
| CRO R13 (reranker normative-force blindness) | RE proposed post-reranker obligation-aware scoring. Adopt as design requirement; calibrate via evaluation. |
| Obligation-level as `should` filter (RE) vs mandatory for CO/RM (CRO) | Maintain as soft boost in retrieval filter; post-retrieval obligation annotation must surface in results payload for Govern band. |

### Agreements across all lanes

- **Embedding + sparse**: BGE-M3 (single model, consistent tokenization, multilingual sparse).
- **Fusion**: RRF k=60 default, DBSF upgrade path.
- **Reranker**: bge-reranker-v2-m3, mandatory evaluation gate (≥3pp improvement).
- **Chunking**: H2-level, 100-800 tokens, TL;DR per chunk, mandatory footer metadata.
- **Payload**: ~22 fields, ~14 indexed. `obligation_level` and `audience` as soft retrieval boosts.
- **Cross-references**: Dual (inline + structured). Single-hop at retrieval; multi-hop deferred.
- **Versioning**: UUIDv5, two-dimensional, `supersedes`/`superseded_by`/`superseded_at`.
- **Temporal default**: latest effective, not superseded, excluding draft/withdrawn.
- **"I don't know"**: 5 trigger types, explicit abstention with reason + referral + no partial answer.
- **Evaluation**: Per-profile × per-language, recall@20 ≥ 0.85 (0.90 Govern), nDCG@10 ≥ 0.75.
- **Audit trail**: Mandatory, 10-year retention, structured JSON.
- **Risk register**: 14 risks, 4 Critical requiring mandatory mitigation.

### Outstanding objections / gaps

None recorded (Phase B is own-lane proposals only; cross-critique begins in Phase C).

### Next phase / next round topic

**Round 3 — Phase C (Cross-examine)**: Each agent critiques the other lanes' proposals for coherence, feasibility, and compliance impact. The cross-lane alignment table above is the starting point.
