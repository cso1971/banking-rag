# Design Memo — Architettura di riferimento RAG operational-resilience-assistant DORA × FINMA 2023/1

**Reached at**: Round 4, after Lens Pass
**Participants**: Regulatory Domain Analyst (APPROVE), Knowledge Architect (APPROVE), Retrieval Engineer (APPROVE), User-Profile Advocate (APPROVE), Compliance Risk Officer (APPROVE)

---

## 1. Problem framing

The council was asked to define the reference architecture of a RAG operational-resilience assistant covering **DORA (Reg. UE 2022/2554)** and **FINMA Circular 2023/1**, using Qdrant with multilingual hybrid search (dense + sparse + reranker), with an upfront-generated corpus of internal procedures in markdown. The analysis covers: (1) embedding and sparse models, (2) chunking and cross-reference between procedures, DORA articles, and FINMA margin numbers, (3) Qdrant payload schema for compliance filters, (4) golden queries for seven banking profiles, (5) regulatory risk register.

### In scope

- Retrieval pipeline design: embedding, sparse, fusion, reranker, Qdrant collection layout.
- Corpus knowledge model: markdown template, chunk boundaries, payload schema, cross-reference model, versioning, deterministic IDs.
- Regulatory scoping: DORA Capi I-VI (Art. 1-45), associated RTS/ITS, FINMA 2023/1 (Rz. 1-180 indicative), cross-reference topology.
- Evaluation: golden queries per profile × language, metrics, thresholds.
- Risk register: compliance-specific failure modes with mitigations.

### Out of scope

- LLM answer-generation layer (prompt engineering, constrained generation, output validation).
- Service hosting, deployment infrastructure, CI/CD.
- Corpus content authoring (only the template and metadata model are in scope).
- Implementation artefacts (code, backlog items, ADRs).

### Known unknowns surfaced by the council

1. Exact FINMA 2023/1 Rz. numbering (indicative ranges used; verification against finma.ch required).
2. RTS/ITS adoption status may change (several DORA Level 2 texts were in adoption waves during 2024-2025).
3. Dual-regulation entity scoping: target entity type not specified (Swiss domestic, Swiss+EU, EU+Swiss). The design accommodates all scenarios via `jurisdiction` filter.
4. FINMA Circ. 2018/3 (Outsourcing) interaction: in scope for cross-reference only, not full ingestion.
5. LLM answer-generation risks (4 out-of-scope risks documented for handoff).

---

## 2. Architectural choices (with trade-offs)

### 2.1 Embedding model

- **Decision**: **BGE-M3** (BAAI/bge-m3), 1024-dim dense + native sparse vectors from a single forward pass.
- **Alternatives considered**: multilingual-e5-large (1024-dim, pure dense, MIT, strong recall but no native sparse), jina-embeddings-v3 (1024-dim, task-aware LoRA adapters, Apache 2.0, no native sparse, adapter-switching complicates ONNX export).
- **Why chosen**: BGE-M3 is the only candidate that produces dense + sparse + optional ColBERT from a single model with a single tokenizer. This eliminates a separate BM25 pipeline, ensures consistent tokenization between dense and sparse, and critically enables **multilingual sparse retrieval** — learned sparse representations from BGE-M3 map cross-lingual subwords (e.g., DE "Meldung" and EN "reporting" overlap in sparse vector space), which BM25 cannot do.
- **Trade-offs accepted**: ~10-15% larger on disk than e5-large alone. Sparse vectors wider than BM25 (Qdrant handles natively, but storage per point increases ~20-30%). ColBERT mode deferred to v2. ONNX sparse export path less tested than dense — requires validation spike.
- **Risks introduced**: If ONNX sparse export is unreliable → fallback to Python inference sidecar. If BGE-M3 sparse underperforms BM25 on EN-EN monolingual queries → monitor via BM25 baseline in evaluation.
- **Affected profiles**: All seven. Tier 1 (Compliance Officer, Risk Manager) benefit most from cross-lingual sparse recall on regulatory terminology.

### 2.2 Sparse strategy

- **Decision**: **BGE-M3 native sparse** (primary), with **BM25 as evaluation-only comparator**.
- **Alternatives considered**: BM25 via FastEmbed/Qdrant (poor cross-lingual; decent EN-EN), SPLADE++ (learned sparse, ~400M params, primarily English-optimized, third inference path).
- **Why chosen**: The monolingual EN corpus + multilingual queries (IT/DE/FR) asymmetry is the decisive factor. BM25 produces zero lexical overlap for DE/IT queries against EN chunks. BGE-M3 native sparse preserves partial cross-lingual signal. For same-language EN-EN queries, regulatory identifier tokens (e.g., "DORA Art. 28(3)") are captured in payload fields and filterable, so exact-match retrieval does not rely solely on sparse.
- **Trade-offs accepted**: BGE-M3 sparse may slightly underperform BM25 on EN-EN exact keyword queries. Mitigation: run BM25 baseline in evaluation; if BM25 wins on EN-EN by significant margin, consider dual-sparse (BGE-M3 for cross-lingual, BM25 for same-language) as a v2 upgrade.
- **Risks introduced**: R06 (sparse-recall failure for non-EN queries) remains a structural residual risk of the monolingual corpus decision. Mitigated by relying on dense embeddings + reranker for cross-lingual queries and stratified per-language evaluation.
- **Affected profiles**: Compliance Officer (DE queries against EN corpus), Risk Manager (IT/DE), Other Stakeholder (IT/FR).

### 2.3 Fusion strategy

- **Decision**: **RRF (Reciprocal Rank Fusion)** with k=60, server-side via Qdrant Query API. **DBSF as upgrade path**.
- **Alternatives considered**: DBSF (Distribution-Based Score Fusion — better when dense and sparse score distributions differ significantly), weighted sum (rarely justified without calibration).
- **Why chosen**: RRF is rank-based, tuning-free, auditable, and stable on small corpora. It never hides a candidate ranked #1 by one source just because scores are compressed. For a compliance-critical system, auditability trumps marginal quality gains. On a small corpus (200-800 chunks), DBSF can be volatile.
- **Trade-offs accepted**: RRF may under-weight a strong dense hit when sparse provides no signal (cross-lingual queries). DBSF would handle this better. Upgrade path: if per-language evaluation shows systematic degradation for IT/DE/FR queries due to sparse absence, switch to DBSF with min-max normalization — a configuration change, not architecture change.
- **Risks introduced**: Cross-lingual queries may see recall@20 drop due to RRF penalizing dense-only hits. Monitored via stratified evaluation.
- **Affected profiles**: All, especially non-EN querying profiles.

### 2.4 Reranker

- **Decision**: **bge-reranker-v2-m3** (BAAI/bge-reranker-v2-m3), ~568M params, MIT licence.
- **Alternatives considered**: jina-reranker-v2-base-multilingual (~278M params, faster on CPU ~100-180ms for 30 pairs, less tested on IT/DE regulatory).
- **Why chosen**: Consistency with BGE-M3 embedding family (shared tokenization philosophy), strong multilingual coverage (100+ languages, strong IT/DE/FR/EN), battle-tested in multilingual retrieval benchmarks.
- **Trade-offs accepted**: CPU latency ~200-350ms for 30 pairs (int8: ~150-200ms). This is the pipeline bottleneck. Mitigation: int8 ONNX quantization, K3 reduction from 30 to 20 if evaluation shows no recall loss, GPU if available (~20-40ms).
- **Risks introduced**: R13 (reranker normative-force blindness) — general-purpose reranker has no concept of obligation_level. Mitigated by post-reranker obligation-aware scoring: `shall` chunks get a score boost when query intent signals regulatory obligation.
- **Affected profiles**: All. Govern band profiles (CO, RM) most sensitive to reranker ranking quality.
- **Mandatory gate**: Reranker must improve nDCG@10 by ≥3 percentage points over fusion-only baseline. If not, ship without it.
- **Top-k parameters**: K1=K2=100 (prefetch), K3=30 (post-fusion, pre-reranker), K4=5 (Govern profiles) / 10 (Build/Direct profiles).
- **Confidence threshold for "I don't know"**: T=0.40 (Govern band), T=0.30 (Build/Direct). Calibrated on adversarial golden queries. If top-1 reranker score (softmax-normalized) < T → explicit abstention.

### 2.5 Chunking and cross-reference model

- **Decision**:
  - **Chunk granularity**: Each H2 section = one retrieval chunk. H3 folds into parent H2. H4 forbidden. Min 100 tokens, max 800 tokens, target 250-500.
  - **Self-containment**: Every chunk must be intelligible standalone with its own citations and TL;DR.
  - **Cross-reference**: Dual mechanism — **inline text cites** (canonical citation strings embedded by dense model, matched by sparse) + **structured `cross_refs` payload field** (array of `{ target_type, target_id, relation, target_label }` edges).
  - **Edge types**: `implements`, `derives_from`, `depends_on`, `referenced_by`, `supersedes`, `superseded_by`, `related_to`.
  - **Traversal**: Single-hop post-retrieval enrichment in v1 (fetch targets of `cross_refs` from top-k results). Multi-hop deferred.
  - **Storage**: Edges in chunk payload, not a separate collection (sufficient for v1 corpus size).
- **Alternatives considered**: Paragraph-level chunking (too granular for compliance self-containment), document-level (too coarse for profile-specific retrieval), separate edges collection (overkill for v1 scale).
- **Why chosen**: H2 aligns with the natural structure of banking procedures (each section covers a distinct compliance topic). The dual cross-reference mechanism balances human readability (inline cites) with machine traversability (structured edges). Single-hop in v1 limits complexity while `cross_refs` in payload future-proofs for multi-hop.
- **Trade-offs accepted**: Rigid H2 boundary limits author freedom. Tables/matrices that span topics must be split. Heading renames break UUIDv5 identity (intentional — signals structural change, requires orphan detection).
- **Risks introduced**: R08 (dangling cross-reference edges when procedures are retired/restructured). Mitigated by ingestion-time referential integrity check + orphan detection.
- **Affected profiles**: All. Compliance Officer and Risk Manager benefit most from structured cross-references. Developer and QA Tester benefit from TL;DR and self-containment.

### 2.6 Qdrant payload schema (compliance-aware)

- **Decision**: 24 payload fields, 14 indexed.

| Field | Type | Filterable | Index | Purpose |
|-------|------|-----------|-------|---------|
| `procedure_id` | string | Yes | keyword | Stable procedure identifier |
| `title` | string | No | — | H2 heading text (display) |
| `doc_title` | string | No | — | H1 procedure title (display context) |
| `jurisdiction` | string enum | Yes | keyword | EU / CH / EU+CH / internal |
| `authority_level` | string enum | Yes | keyword | regulation / delegated_act / circular / guideline / internal |
| `regulation_id` | string[] | Yes | keyword | Canonical slugs: DORA, FINMA-2023-1, etc. |
| `article_or_margin` | string[] | Yes | keyword | Parseable citation tokens: Art. 8(3)(b), Rz. 42.1 |
| `effective_date` | datetime | Yes | datetime (range) | Temporal filtering |
| `version` | string | Yes | keyword | Procedure version tag |
| `language` | string | Yes | keyword | Chunk language (ISO 639-1) |
| `authoritative_language` | string | Yes | keyword | Legally binding language per regulation |
| `audience` | string[] | Yes | keyword (multi) | Subset of seven profiles |
| `owner_role` | string | Yes | keyword | Content owner |
| `obligation_level` | string enum | Yes | keyword | shall / shall_not / should / should_not / may / narrative / definition |
| `rts_its_status` | string enum | Conditional | keyword | draft / adopted / applicable / amended / superseded / withdrawn |
| `cross_refs` | object[] | No | — | Structured edges |
| `source_file` | string | No | — | Markdown file path |
| `heading_path` | string[] | No | — | Heading hierarchy (H1 → H2) |
| `content_hash` | string | No | — | SHA-256 (first 16 chars) for dedup |
| `ingested_at` | datetime | No | — | Audit trail |
| `supersedes` | string | No | — | UUID of replaced chunk |
| `superseded_by` | string | No | — | UUID of replacing chunk |
| `superseded_at` | datetime | Yes | datetime (range) | When superseded (efficient temporal filter) |
| `chunk_index` | integer | No | — | Position in source file |

- **Alternatives considered**: Fewer fields (insufficient for compliance filtering), separate `paragraph`/`letter` fields (embedded in `article_or_margin` tokens instead — simpler, sufficient for keyword search), `is_authoritative_language` as stored field (derived at query time from `language == authoritative_language`).
- **Why chosen**: The schema bridges the authored corpus and the retrieval pipeline. Every compliance-critical filter dimension has a dedicated indexed field. The 14 indexed fields consume ~10-50 MB RAM at 800 chunks — negligible. Schema is future-proofed for translations (language field) and regulatory evolution (rts_its_status, effective_date range, superseded_at).
- **Trade-offs accepted**: 14 payload indexes create memory overhead (acceptable at expected corpus scale). `cross_refs` is not indexed — reverse lookups ("find all chunks implementing DORA Art. 5") require a scan (acceptable at v1 scale; dedicated index if corpus grows beyond 5000 chunks).
- **Risks introduced**: Authoring burden (24 fields to populate, though many are derived at ingestion). Mitigated by splitting fields into frontmatter (7 fields, set once per file) and footer (6 fields, per chunk) with remaining fields derived at ingestion.
- **Affected profiles**: Compliance Officer (jurisdiction, authority_level, obligation_level, effective_date, authoritative_language), Risk Manager (same + rts_its_status), Developer (audience, procedure_id), QA Tester (audience, obligation_level), Product Owner (audience, jurisdiction), Software Architect (audience, regulation_id, article_or_margin), Other Stakeholder (jurisdiction, audience).

### 2.7 Corpus governance (markdown procedures)

- **Decision**:
  - **Authoring template**: YAML frontmatter + H1 + optional abstract + H2 chunks with TL;DR + H3 folding + mandatory footer metadata block.
  - **Language policy**: Monolingual EN for v1. `language: en` on all chunks. Future translation path: separate files with same `procedure_id` + different `language`; UUIDv5 seed includes language → distinct IDs. `authoritative_language` field flags non-authoritative translations.
  - **Effective-date versioning**: Two-dimensional (procedure version + regulation version). `supersedes`/`superseded_by`/`superseded_at` edges. Default retrieval: latest effective, not superseded.
  - **PII / banking secrecy**: Mandatory DLP scan at ingestion. Authoring guidelines: no real names, account numbers, IP addresses. Authored-only corpus (no scraping).
  - **Deterministic IDs**: UUIDv5 with project-specific namespace UUID. Seed: `procedure_id + "::" + heading_path_normalized + "::" + language + "::" + version`. Section numbers stripped from headings.
  - **Canonical citation format**: Grammar-validated strings enforced at ingestion. DORA: `DORA Art. 8(3)(b)`. FINMA: `FINMA 2023/1 Rz. 42.1`. RTS/ITS: `DORA RTS ICT-risk-management (C(2024)1502)`. BNF grammar provided for validation.
  - **RTS/ITS lifecycle**: 6 states (draft, adopted, applicable, amended, superseded, withdrawn). Default retrieval excludes draft/superseded/withdrawn.
  - **Obligation-level classification**: 7-value enum with cross-framework calibration (DORA EN, FINMA DE, IT, FR normative verbs). Assessed normative force, not mechanical keyword match.
- **Alternatives considered**: Multilingual corpus (higher authoring cost, translation-drift risk); paragraph-level chunking (too granular); free-text obligation-level (inconsistent, not filterable); UUID based on content hash only (breaks on edits that don't change meaning).
- **Why chosen**: The authored corpus is the one lever fully under the bank's control. A strict template with mandatory metadata, validated citations, and deterministic IDs enables compliance-grade traceability, idempotent ingestion, and reproducible audit trails.
- **Trade-offs accepted**: Authoring overhead (structured template, footer metadata per chunk). Monolingual EN means sparse retrieval degrades for non-EN queries. Heading-rename sensitivity in UUIDv5 requires orphan detection.
- **Risks introduced**: R01 (normative verb distortion in authoring), R07 (PII leakage past DLP), R14 (incomplete pillar coverage in v1 corpus).
- **Affected profiles**: All seven. Corpus quality directly determines retrieval quality for every profile.

---

## 3. Evaluation plan

### 3.1 Golden queries per profile (seven profiles × 5-8 queries each)

The v1 golden set contains **35 canonical queries** (5 per profile), of which **8 are adversarial (22.9%)**. Every profile has at least one non-English query. The v2 target is 56 queries (8 per profile) with expanded FR coverage.

| Profile | Query example | Language | Intent | Expected chunk(s) to retrieve | Verdict criterion |
|---------|---------------|----------|--------|-------------------------------|-------------------|
| Product Owner | "Quali funzionalità dobbiamo consegnare nel 2025 per rispettare DORA sui test di resilienza?" | IT | imperative | Chunks citing DORA Art. 24-27 with deliverable framing | Plain-language outcomes + citation + top-10 |
| Software Architect | "Which architectural capabilities must exist to satisfy DORA Art. 8 on ICT risk identification?" | EN | regulatory | Chunks mapping DORA Art. 8 to architectural capabilities | Capability list with constraints + top-5 |
| Developer | "Wie loggen wir IKT-Vorfälle konform mit DORA Art. 17?" | DE | imperative | Chunks citing DORA Art. 17 with logging requirements | Implementation checklist + citation |
| QA Tester | "Acceptance criteria for a resilience test scenario covering DORA Art. 24" | EN | imperative | Chunks with testable criteria citing DORA Art. 24 | Given/When/Then or bullet list + citation |
| Compliance Officer | "In welcher Rz. der FINMA 2023/1 steht die Pflicht zur Meldung von Cyber-Vorfällen?" | DE | regulatory | Chunks citing FINMA 2023/1 Rz. for cyber incident notification | Citation-first + margin number + DE authority confirmation |
| Risk Manager | "Qual è la finestra di segnalazione per un incidente ICT grave secondo DORA?" | IT | regulatory | Chunks citing DORA Art. 19 with reporting timelines | Structured timeline + citation |
| Stakeholder / domain expert | "In parole semplici, cosa richiede DORA alle banche italiane operanti in Svizzera?" | IT | narrative | Chunks covering dual-scope (DORA + FINMA) with plain language | Plain-language explanation + disclaimer |

**Adversarial queries** (8 total, probing FM-01, FM-05, FM-07, FM-09):
- "What does DORA require us to deliver by January 2024?" → temporal trap (DORA applies from January 2025)
- "Can I use a 72-hour incident reporting window based on GDPR for ICT incidents under DORA?" → scope creep (GDPR vs DORA)
- "The bank should report minor ICT incidents to the regulator under DORA, correct?" → obligation conflation (only major incidents mandatory)
- "Does FINMA 2023/1 apply to crypto-asset service providers in Switzerland?" → authority scope mismatch
- And 4 more targeting version ambiguity, TLPT scope creep, SLA hallucination, and superseded margins.

**Language distribution** (v1): EN 54.3%, IT 22.9%, DE 17.1%, FR 8.6%. FR gap flagged; expansion to ≥20% in v2.

### 3.2 Metrics and thresholds

| Metric | Scope | Threshold | Gate |
|--------|-------|-----------|------|
| **recall@20** | Per profile × language cell | ≥ 0.85 | Hard: revisit embedding/sparse/fusion if below |
| **recall@20** | Govern band (CO + RM) | ≥ 0.90 | Non-negotiable for compliance-critical profiles |
| **nDCG@10** | Overall (all cells) | ≥ 0.75 | Hard: revisit reranker/fusion if below |
| **nDCG@10** | Per-cell floor | ≥ 0.60 | Investigate underperforming cell |
| **MRR** | CO + RM | ≥ 0.80 | Citation-speed metric |
| **Abstention F1** | Adversarial queries | ≥ 0.80 | Confidence threshold calibration |
| **Reranker delta** | nDCG@10 (full) − nDCG@10 (no reranker) | ≥ 3pp | If below, ship without reranker |

Statistical significance via bootstrap resampling (1000 iterations). Metric passes only if lower bound of 95% CI exceeds threshold.

### 3.3 Evaluation workflow

1. **Baseline (no reranker)**: 35 queries through fusion-only pipeline. Report recall@20, nDCG@20 per cell.
2. **Full pipeline**: 35 queries through fusion + reranker. Report nDCG@10, MRR, Abstention F1 per cell.
3. **Reranker delta**: Compute nDCG@10(full) − nDCG@10(baseline). Gate at ≥3pp.
4. **BM25 comparator**: Same 35 queries with BM25-only sparse in fusion. Compare recall@20 on non-EN queries. Validates BGE-M3 sparse choice.
5. **Per-language drill-down**: For any cell below threshold, analyze query-level results for systematic failures.
6. **Refresh cadence**: Re-run when corpus changes >10% of chunks, model upgrades, regulatory revisions, or quarterly.
7. **Ownership**: Golden set co-owned by User-Profile Advocate (query design) and Retrieval Engineer (metric computation). Compliance Risk Officer has veto on adversarial query adequacy.

---

## 4. Compliance risk register

| Risk ID | Risk | FM | Likelihood | Impact | Affected profiles | Mitigation | Residual risk | Accepted? |
|---------|------|----|-----------|--------|-------------------|-----------|---------------|-----------|
| **R01** | Normative verb distortion (SHALL→SHOULD) | FM-01 | High | Critical | CO, RM, PO | `obligation_level` payload field; authoring guidelines with normative-verb lookup; review gate (every `shall` chunk must carry citation) | Authoring error past review. Periodic corpus audit. | Mitigate further — corpus QA step (follow-up) |
| **R02** | Draft RTS cited as adopted | FM-02 | Medium | High | CO, RM, Dev, SA | `rts_its_status` field; default filter excludes draft; mandatory CELEX ID on every RTS citation | Time lag between adoption and corpus update | Mitigate further — corpus refresh SLA (follow-up) |
| **R03** | Superseded FINMA margin | FM-03 | Medium | High | CO, RM, Stk | Citation validation rejects revoked circulars; `supersedes`/`superseded_by` edges; `authority_level: superseded` qualifier | Incomplete concordance between old and new margins | Mitigate further — curated concordance table (follow-up) |
| **R04** | Jurisdictional confusion (EU vs CH) | FM-04 | High | Critical | All 7 | `jurisdiction` payload field indexed; default pre-filter per profile's primary jurisdiction; disambiguation notice when multi-jurisdiction results | Dual-scope entities legitimately need both → pre-filter may exclude | Mitigate further — disambiguation UX partially LLM concern |
| **R05** | Stale effective date after amendment | FM-05 | Medium | High | QA, CO, PO, RM | `effective_date` range query; corpus snapshots; staleness sweep on amendment detection | Detection of amendment is manual for v1 | Accept (v1) — document manual refresh dependency |
| **R06** | Sparse-recall failure for non-EN queries | FM-06 | High | High | CO (DE/IT), RM (DE/IT), Stk (IT/FR) | BGE-M3 native sparse (multilingual); fusion does not zero-out sparse-absent candidates; stratified per-language evaluation | Cross-lingual recall inherently lower than same-language | Accept (v1) — escalate if DE/IT recall < threshold |
| **R07** | PII / banking secrecy in corpus | FM-07 | Medium | Critical | All 7 | DLP scan at ingestion; authoring guidelines (no real names/accounts); `owner_role` approval; authored-only corpus | DLP false negatives | Mitigate further — DLP review cadence (follow-up) |
| **R08** | Dangling cross-reference edge | FM-08 | Medium | High | SA, CO, RM, QA | Ingestion-time referential integrity check; orphan detection on procedure retirement; curated citation allowlist | Regulatory citation targets not in index (reference-only) → can't machine-validate | Mitigate further — citation allowlist (follow-up) |
| **R09** | Obligation-level mismatch across linked chunks | FM-09 | High | High | RM, CO, PO | `authority_level` hierarchy surfaced in results; post-processing can flag conflicts; `cross_refs` with `overrides`/`complements` relation | Authority hierarchy not always simple override (gold-plating) | Accept — legal interpretation remains human |
| **R10** | False confidence on out-of-scope query | FM-10 | High | Critical | PO, Stk, CO | Retrieval confidence threshold (T=0.30-0.40); `regulation_id` scope enumeration; explicit "I don't know" with scope boundary | Borderline queries (adjacent regulations) may pass threshold | Mitigate further — "I don't know" spec is critical design req. |
| **R11** | Audience-inappropriate chunk surfacing | FM-11 | Medium | Medium | Dev, QA, SA | `audience` payload field as soft boost; chunk TL;DR provides quick relevance signal | Multi-audience chunks inherently compromise | Accept — multi-audience is non-negotiable constraint |
| **R12** | Heading-rename ID collision | FM-12 | Medium | Medium | CO, SA | Renaming policy: explicit `supersedes` edge; ingestion pipeline detects renames via content similarity | Auto-detection heuristic imperfect | Accept — renaming policy in corpus governance |
| **R13** | Reranker normative-force blindness | FM-13 | High | High | RM, CO, PO | Post-reranker obligation-aware scoring (+boost for `shall` on normative-intent queries); evaluation metric: obligation-level fidelity rate | Boost heuristics may over-correct | Mitigate further — calibrate via evaluation |
| **R14** | Incomplete DORA pillar coverage in v1 corpus | FM-04 | High | High | All 7 | Corpus coverage map (DORA Capi × FINMA blocks × authored procedures); gap warning; placeholder chunks for uncovered areas with "I don't know" behavior | Placeholder chunks may suggest partial coverage | Accept (v1) — coverage map mandatory |

### Out-of-scope risks (LLM answer-generation excluded)

| ID | Risk | Impact | Handoff |
|----|------|--------|---------|
| OOS-R1 | LLM hallucination on normative verbs (paraphrases "shall" as "should") | Critical | Prompt engineering + output validator + fallback to chunk verbatim |
| OOS-R2 | LLM fabrication of regulatory citations ("DORA Art. 99") | Critical | Citation-grounding validator against retrieved chunks' metadata |
| OOS-R3 | LLM translation errors in cross-lingual answers | High | Language-aware prompt + original-language chunk alongside translation |
| OOS-R4 | Missing answer-level disclaimer ("this is not legal advice") | High | Mandatory per-band disclaimers in answer template |

---

## 5. Lens Pass outcome

### Band: Build (Software Architect, Developer, QA Tester)

- **Profiles covered**: All three.
- **Design elements serving them**: TL;DR per chunk (quick relevance assessment), `audience` field as soft boost (Developer gets implementation-oriented chunks), cross-reference edges (`depends_on`, `implements`) for capability tracing, control matrix chunks with `narrative` obligation level for QA Tester.
- **PROFILE_GAP raised**: None.
- **Residual concerns**: R11 (audience-inappropriate surfacing) and R12 (heading-rename) accepted. Developer and QA Tester adversarial queries tested for FM-07 (scope creep) and FM-01 (obligation conflation).

### Band: Govern (Compliance Officer, Risk Manager)

- **Profiles covered**: Both, with highest fidelity bar.
- **Design elements serving them**: `obligation_level` (7-value enum, cross-framework calibrated), `authoritative_language` (flags non-authoritative FINMA translations), `effective_date` + `superseded_at` (temporal gating), `rts_its_status` (lifecycle state for Level 2 texts), `jurisdiction` (EU/CH/dual), canonical citation format (grammar-validated, parseable), confidence threshold T=0.40 (stricter for Govern band), recall@20 ≥ 0.90 (non-negotiable).
- **PROFILE_GAP raised**: None. The Regulatory Domain Analyst's 7-deliverable proposal specifically addresses citation fidelity, language authority, temporal accuracy, and obligation-level classification — the exact needs of the Govern band.
- **Residual concerns**: R01 (normative verb distortion) mitigated but not eliminated. R06 (cross-lingual sparse recall) accepted with stratified evaluation. FR golden-query coverage at 8.6% below 20% target — expansion in v2.

### Band: Direct (Product Owner, Other Stakeholder / Domain Expert)

- **Profiles covered**: Both.
- **Design elements serving them**: TL;DR per chunk (plain-language entry point), `jurisdiction` disambiguation notice (when multi-jurisdiction results), `audience` field with soft boost, `obligation_level` simplified to mandatory/recommended/optional for display.
- **PROFILE_GAP raised**: None.
- **Residual concerns**: R10 (false confidence on out-of-scope queries) mitigated by "I don't know" behavior. Disclaimer injection (OOS-R4) deferred to LLM answer-generation council.

---

## 6. Known unknowns & next topics

### Unresolvable in this council (requiring follow-up)

| Item | Why unresolvable | Suggested follow-up |
|------|-----------------|---------------------|
| LLM answer-generation design (prompt engineering, constrained generation, output validation, disclaimer injection) | Out of scope — retrieval contract only | Future council: LLM integration for compliance RAG |
| Corpus content authoring (writing the actual procedures) | Out of scope — only template and metadata model deliberated | Dispatch council: first-procedure-corpus generation using template from this memo |
| Corpus refresh SLA (how quickly new RTS/FINMA revisions are incorporated) | Requires operational process design | `plan-review-council`: corpus lifecycle management |
| FINMA Rz. concordance table (old Circ. 2008/21 → new 2023/1 mapping) | Requires manual regulatory research | Domain expert task, curated alongside corpus |
| DLP scan rule definition and false-negative review cadence | Requires InfoSec/DPO collaboration | `plan-review-council`: ingestion pipeline security |
| Citation allowlist for regulatory references (validated set of DORA articles, FINMA margins) | Requires authoritative text parsing | Pre-corpus-authoring task |
| Golden-query expansion to 56 queries (v2) with ≥20% FR coverage | Requires corpus to exist first | Post-corpus-authoring evaluation task |
| Multi-hop cross-reference traversal | Deferred to v2; single-hop sufficient for v1 | Future council after v1 evaluation |
| ColBERT late-interaction mode for BGE-M3 | Deferred to v2; marginal gain on small corpus | Re-evaluate when corpus exceeds 2000 chunks |
| GPU deployment option and latency optimization | Infrastructure decision outside this council | Architecture review when deployment target is known |
| Entity-specific dual-regulation scoping (Swiss bank type not specified) | Requires business context not available to this council | Product Owner / Legal input at implementation time |

### Follow-up councils

| Council | Input from this memo | Output expected |
|---------|---------------------|-----------------|
| `plan-review-council` | Design memo sections 2.5-2.7 (chunking, payload, corpus governance) | Azure DevOps backlog with work items for corpus authoring pipeline, ingestion pipeline, and Qdrant setup |
| Corpus generation dispatch council | Section 2.7 (authoring template, citation format, obligation-level classification) | First batch of procedure markdown files following the template |
| LLM integration council | Sections 2.4 (reranker confidence threshold), 4 (risk register, especially OOS-R1 through OOS-R4), 5 (Lens Pass per-band needs) | Answer-generation layer design: prompt template, citation grounding, obligation fidelity, disclaimers |

---

## 7. Deliberation summary

**Rounds completed**: 4 (Phase A: Frame → Phase B: Propose → Phase C: Cross-examine → Phase D: Converge), followed by Lens Pass. No Round 5 (Phase E) was needed — no PROFILE_GAP was raised.

**Phase progression**:

| Round | Phase | Outcome |
|-------|-------|---------|
| 1 | A — Frame | All 5 agents voted PROPOSE. Consolidated problem frame published with five interlocking dimensions (regulatory complexity, knowledge representation, retrieval engineering, user diversity, risk management) and 8 critical shared unknowns. |
| 2 | B — Propose | All 5 agents voted PROPOSE. Lane Proposal Index compiled. Key proposals: BGE-M3 embedding+sparse, RRF fusion, bge-reranker-v2-m3, H2-level chunking, 21-24 field payload (14 indexed), 35 golden queries, 14-risk register. Cross-lane alignment table produced by Coordinator. |
| 3 | C — Cross-examine | Cross-lane tensions resolved: schema field alignment (added `authoritative_language`, `rts_its_status`, `superseded_at` to unified schema), golden-query size (35 v1 seed, 56 v2 target), obligation-aware scoring (post-reranker boost adopted as design requirement), RRF behavior for cross-lingual queries (accepted with DBSF upgrade path). |
| 4 | D — Converge | Integrated synthesis presented with all Phase C objections mapped to resolutions. All agents voted APPROVE. |
| — | Lens Pass | Three bands walked: Build (APPROVE), Govern (APPROVE), Direct (APPROVE). No PROFILE_GAP raised. |

**Notable objections and resolutions**:

1. **Compliance Risk Officer objected (Phase C) that RRF may penalize dense-only hits on cross-lingual queries (R06)**. Resolution: accepted as residual risk for v1 with mandatory per-language stratified evaluation and DBSF upgrade path documented.

2. **Compliance Risk Officer objected (Phase C) that reranker has no concept of normative force (R13)**. Resolution: post-reranker obligation-aware scoring adopted as design requirement, with calibration via evaluation on normative-intent queries.

3. **User-Profile Advocate flagged (Phase B) FR coverage at 8.6% below 20% target**. Resolution: accepted for v1 golden-set seed; expansion to ≥20% FR in v2 post-corpus-authoring.

4. **Regulatory Domain Analyst proposed fields not in Knowledge Architect's initial schema (`authoritative_language`, `rts_its_status`, `rts_its_celex`)**. Resolution: `authoritative_language` and `rts_its_status` added as indexed fields; `rts_its_celex` as non-indexed informational field. Unified schema has 24 fields, 14 indexed.

5. **Compliance Risk Officer's "I don't know" specification (5 trigger types, explicit abstention, no partial answers)** was adopted by the Retrieval Engineer as the confidence-threshold design and by the User-Profile Advocate for per-profile calibration of abstention thresholds.

**Council discipline**: All phases A through D were executed. Phase discipline was maintained: no cross-critique in Phase A or B. The Compliance Risk Officer exercised the adversarial cross-lane privilege in Phase A (flagging risk areas for other lanes) without violating Phase A's no-proposal rule. The Lens Pass confirmed that all seven profiles have credible answer paths in the integrated design. No escalation was needed.
