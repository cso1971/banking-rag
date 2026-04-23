# Phase A-B Handoff — Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA × FINMA 2023/1

## 1. Metadata

- **Council model**: `compliance-rag-deliberation`
- **Session**: 1 of 2 (frame-propose)
- **Session 1 topic slug**: `scegliere-l-embedding-multilingua-e-la-strategia-sparse-fusion-per-il-primo-slic-ab7f6ca8`
- **Session 1 log folder**: `council-log/scegliere-l-embedding-multilingua-e-la-strategia-sparse-fusion-per-il-primo-slic-ab7f6ca8/`
- **Generated at**: `2026-04-22T00:00:00Z`
- **Coordinator prompt**: `agents/coordinator-frame-propose.md`
- **Config used**: `council.config.frame-propose.json`
- **Next phase**: C — Cross-examine (to be run in Session 2 with `council.config.cross-converge.json`)

### Participants and Phase B votes

| Role | Teammate name | Phase A vote | Phase B vote |
|------|---------------|--------------|--------------|
| Regulatory Domain Analyst | `Regulatory Domain Analyst` | `PROPOSE` | `PROPOSE` |
| Knowledge Architect | `Knowledge Architect` | `PROPOSE` | `PROPOSE` |
| Retrieval Engineer | `Retrieval Engineer` | `PROPOSE` | `PROPOSE` |
| User-Profile Advocate | `User-Profile Advocate` | `PROPOSE` | `PROPOSE` |
| Compliance Risk Officer | `Compliance Risk Officer` | `PROPOSE` | `PROPOSE` |

---

## 2. Topic (as received)

> Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA x FINMA 2023/1 del RAG di compliance. Deliverable atteso (nel decision.md di Sessione 2): sezioni 2.1 (embedding), 2.2 (sparse), 2.3 (fusion) del design memo, con trade-off motivati. Candidati dense: BGE-M3, multilingual-e5-large, jina-embeddings-v3. Candidati sparse: BM25, SPLADE++, BGE-M3 native sparse. Candidati fusion: RRF, DBSF. Niente codice, niente backlog.

---

## 3. Phase A — Consolidated Frame

### 3.1 In-scope questions

- Which multilingual dense embedding (BGE-M3, multilingual-e5-large, jina-embeddings-v3) best serves cross-lingual retrieval across IT/DE/FR/EN for banking-regulatory procedure text?
- Which sparse strategy (BM25 via FastEmbed, SPLADE++, BGE-M3 native sparse) best handles regulatory identifiers (`Art. X`, `Rz. Y`), compliance terminology, and multi-language lexical matching?
- Which fusion strategy (RRF, DBSF) balances profile-specific retrieval needs — precision for Govern band, recall for Build band, readability for Direct band — without masking jurisdictional or normative-force distinctions?

### 3.2 Out-of-scope

- Code, backlog, deployment artefacts (per topic constraint)
- Reranker choice (section 2.4 of the design memo — noted as coupling point only)
- Full corpus template and payload schema (sections 2.5–2.7 — referenced as coupling points)
- Qdrant collection layout details beyond what interacts with the embedding/sparse/fusion choice

### 3.3 Shared unknowns

- **S1 — Corpus language policy**: Monolingual vs multilingual. Blocks cross-lingual vs same-language assumption. Phase B adopted working assumption: monolingual procedures (IT or EN) with multilingual queries.
- **S2 — Query language distribution across profiles**: Determines which per-language performance asymmetries matter. No empirical data yet.
- **S3 — Chunk size distribution**: Corpus does not exist yet. Determines whether e5-large's 512-token limit is a hard blocker. Phase B adopted: H2-level chunks, 100–600 tokens.
- **S4 — .NET 9 + ONNX constraint from RAG-EPD reference**: May eliminate candidates. Phase B adopted: acknowledged but not binding for analytical scope.
- **S5 — GPU vs CPU-only deployment**: Affects latency budgets. Phase B adopted: CPU-only for first slice.
- **S6 — Risk owner**: Who accepts residual risk. Flagged by CRO; resolution outside council scope.
- **S7 — Evaluation baseline**: No golden set and no corpus yet. RE proposed staged approach (synthetic → pilot → full).

### 3.4 Failure modes identified in Phase A

- `FM-01` — Language-asymmetric retrieval quality: dense models trained predominantly on EN/ZH may systematically degrade on DE/IT, causing silent wrong-language answers for Govern band.
- `FM-02` — Sparse strategy suppresses/amplifies regulatory terminology: BM25 tokenizers may mangle parenthesized citations (Art. 8(3)(b)); SPLADE++ may not have regulatory identifiers in vocabulary.
- `FM-03` — Fusion masks jurisdictional confusion (EU vs CH): RRF/DBSF interleave DORA and FINMA chunks without distinguishing regimes.
- `FM-04` — Embedding cannot distinguish normative force (SHALL vs SHOULD vs MAY): semantically similar but normatively opposite sentences embed to similar vectors.
- `FM-05` — Stale/draft regulatory content surfaced with equal confidence: embedding has no concept of temporal validity.
- `FM-06` — Over-trust amplified by retrieval confidence scores: DBSF normalised scores look like probabilities; reranker ranks relatively, not absolutely.

### 3.5 Back-reference

Full Phase A transcript: [`council-log/scegliere-l-embedding-multilingua-e-la-strategia-sparse-fusion-per-il-primo-slic-ab7f6ca8/round-1.md`](round-1.md).

---

## 4. Phase B — Lane Proposals (compact summary)

### 4.1 Regulatory Domain Analyst

**Summary**:

- Defined **11 mandatory citation fields** (regulation_id, article_or_margin, paragraph, jurisdiction, authority_level, obligation_level, effective_date, language, version, rts_its_id, rts_its_status) with their types and filterable properties.
- Mapped **DORA↔FINMA 2023/1 cross-reference topology** across 5 pillars (ICT risk: high overlap; incident mgmt: medium; resilience testing: partial; third-party: structural divergence; info sharing: low).
- Specified **canonical citation format** for 6 source types (DORA Art. X(Y)(z), FINMA Rz. N.M, etc.) with sparse-tokenization risk ratings per pattern.
- Established **language policy**: DORA equally authentic in IT/DE/FR/EN; FINMA authoritative only in DE; proposed `is_authoritative_language` and `authoritative_language_code` metadata fields.
- Catalogued **10 regulatory identifier patterns** with tokenizer risk ratings (Low to Very High), establishing the test set for sparse strategy evaluation.
- Recommended **dual citation indexing** (chunk body text + `article_or_margin` keyword payload field) to insulate citation retrieval from tokenizer fragility.

**Full text**: [`round-2.md`, heading `### Regulatory Domain Analyst (Phase B)`](round-2.md#regulatory-domain-analyst-phase-b)

### 4.2 Knowledge Architect

**Summary**:

- Proposed **H2-level chunking** (80 soft min, 150–450 target, 600 hard max tokens) with H3 folding into parent H2; footer metadata NOT embedded.
- Defined **10 indexed payload fields** (language, jurisdiction, article_or_margin, effective_date, audience, obligation_level, regulation_id, authority_level, procedure_id) with prefetch composition patterns showing differential filters for dense vs sparse prefetches.
- Proposed **monolingual corpus v1 (Option A)** with four mitigation strategies for the sparse cross-lingual gap (language-filtered sparse prefetch, query-time translation, BGE-M3 native sparse, bilingual sparse index) and a structured path to Option C (translated companions).
- Established **citation token preservation rules** (canonical form, no backticks, no hyperlinks, repeat citation per chunk) ensuring sparse matching works.
- Provided **chunk size sensitivity analysis**: BGE-M3 and jina-v3 comfortable at 600-token max; e5-large needs strict 500-token limit with tokenizer check. Flagged as binding interaction for the embedding choice.
- Proposed `owner_role` as **non-indexed** for v1 (no query pattern requires it).

**Full text**: [`round-2.md`, heading `### Knowledge Architect (Phase B)`](round-2.md#knowledge-architect-phase-b)

### 4.3 Retrieval Engineer

**Summary**:

- **Embedding (2.1): BGE-M3** — 1024-dim dense + native sparse from single model, MIT licence, 8192-token context, ~580 MB INT8 ONNX RAM, ~150–200 ms CPU latency per query. MIRACL nDCG@10: ~0.654 IT, ~0.647 DE. Alternatives rejected: e5-large (no native sparse, tokenizer mismatch risk) and jina-v3 (dual-licence, adapter complexity). ONNX sparse head viability flagged as R-EMB-01.
- **Sparse (2.2): BGE-M3 native sparse** (primary) + BM25 fallback. Multilingual by design; cross-lingual sparse recall estimated 20–40% of same-language (vs BM25's ~0). Zero incremental inference cost. Compatible with 200–500 token chunk range.
- **Fusion (2.3): DBSF α=0.6 dense / β=0.4 sparse** — chosen over RRF because score-magnitude is preserved, enabling the abstention path (DBSF normalised score < 0.45 → low-confidence flag or abstain). RRF k=60 retained as evaluation baseline B4. Jurisdiction handled by pre-filtering at prefetch stage, not by fusion.
- **Qdrant layout**: named vectors (dense=1024 cosine, sparse=dot product), 11 payload indexes (updated to include `is_authoritative_language`), scalar INT8 quantization for dense.
- **Query flow**: profile-band-specific filter construction (Govern: must=[jurisdiction], should=[language,audience]; Build: must=[jurisdiction], should=[audience]; Direct: must=[jurisdiction]). K1=K2=30, K3=20, K4=5. Reranker: bge-reranker-v2-m3.
- **Latency**: ~800–1100 ms total on CPU INT8. Primary SLA lever: reduce K3 from 20 to 10 if budget exceeded. RAM: ~2.3 GB total.
- **Evaluation**: nDCG@5 Govern >= 0.80, Build >= 0.75, Direct >= 0.70. Recall@20 >= 0.90. Staged approach (synthetic → pilot → full corpus). Mandatory ablations: dense-only, sparse-only, DBSF vs RRF (B4), BGE-M3 vs e5-large+BM25.

**Full text**: [`round-2.md`, heading `### Retrieval Engineer (Phase B)`](round-2.md#retrieval-engineer-phase-b)

### 4.4 User-Profile Advocate

**Summary**:

- Defined **31 golden queries** across 7 profiles × 4 languages × 5 intent types, with expected chunk traits and answer shapes per query. Language distribution: EN 45%, IT 29%, DE 19%, FR 6% (FR under-representation flagged).
- Established **profile prioritization**: P1 (CO, RM, PO — retrieval failure = regulatory/risk/scope gap), P2 (SA, Stakeholder), P3 (Dev, QA). Evaluation weighting: P1×3, P2×2, P3×1.
- Defined **per-profile primary metrics with thresholds** and veto rule: CO precision@1 >= 0.85, RM precision@3 >= 0.80, PO recall@10 >= 0.85, SA recall@5 >= 0.80, Dev MRR >= 0.70, QA MRR >= 0.70, Stakeholder MRR >= 0.75. ANY P1 below threshold = stack rejected.
- Proposed **cross-profile fusion equity test**: intra-band delta <= 0.15, inter-band delta <= 0.12, per-profile regression <= 0.08 when switching fusion strategy.
- Proposed **language equity test**: max language delta <= 0.10 (EN/IT/DE), FR provisional <= 0.15.

**Full text**: [`round-2.md`, heading `### User-Profile Advocate (Phase B)`](round-2.md#user-profile-advocate-phase-b)

### 4.5 Compliance Risk Officer

**Summary**:

- Proposed **10-risk register** (R1–R10): R1 language asymmetry (H/H), R2 sparse identifier failure (M/VH), R3 jurisdictional interleaving (M/VH), R4 normative-force conflation (M/VH), R5 stale RTS (M/H), R6 reranker over-confidence (H/M-H), R7 cross-lingual sparse mismatch (H/H), R8 fusion weight miscalibration (M/H), R9 PII leakage (L/VH), R10 ghost citations from FINMA 2008/21 (M/H). Each risk has candidate mitigation, residual risk, and affected profiles.
- Defined **risk-acceptance framework**: residual risk accepted by the *consumer role* (CO, RM, PO, SA) that bears the consequence, not the builder role. Named re-evaluation triggers per risk.
- Proposed **8 adversarial golden queries** (AQ-1 through AQ-8) targeting FM-01 through FM-06 and R10, with explicit trap descriptions and verdict criteria per query.
- Proposed **compliance-grade evaluation thresholds** stricter than RE's: nDCG@10 >= 0.80, MRR (CO/RM) >= 0.85, recall@20 >= 0.90 (all per profile-language cell). recall@10 >= 0.90 for CO/RM specifically. Adversarial pass rate >= 75%.

**Full text**: [`round-2.md`, heading `### Compliance Risk Officer (Phase B)`](round-2.md#compliance-risk-officer-phase-b)

---

## 5. Tentative Cross-Lane Alignment Table

> **Tentative — to be validated in Phase C.**

| Area | Alignment status | Tentative resolution (to be confirmed or rewritten in Phase C) |
|------|-----------------|----------------------------------------------------------------|
| Embedding choice: BGE-M3 | Broad alignment | RE proposes; all lanes' requirements compatible. No alternative proposed. To be confirmed in Phase C after cross-lane scrutiny. |
| Sparse: BGE-M3 native sparse + BM25 fallback | Broad alignment with contingency | RE proposes; KA/RDA requirements compatible. ONNX sparse head viability (R-EMB-01) is implementation risk, not design blocker. |
| Fusion: DBSF α=0.6/β=0.4 | Broad alignment | RE proposes DBSF; CRO explicitly prefers DBSF over RRF (abstention path requires score magnitude; RRF produces rank-only output). UPA equity tests validate both. RRF k=60 = evaluation baseline B4 only. Open item: abstention threshold 0.45 needs pilot-phase calibration. |
| Jurisdiction as hard payload filter | Full alignment | All five lanes agree. No dissent. |
| Monolingual corpus + multilingual queries | Full alignment | KA Option A; all lanes accept with cross-lingual dense as primary mechanism. |
| Dual citation indexing | Full alignment | RDA proposes; KA and RE implement via `article_or_margin` keyword field. |
| obligation_level as metadata | Full alignment | All lanes agree it is payload metadata, not embedding-inferred. |
| Evaluation thresholds | **Tension** | RE: nDCG@10 >= 0.70, MRR Govern >= 0.80. CRO: nDCG@10 >= 0.80, MRR CO/RM >= 0.85. UPA: per-profile metrics differ. Need unified matrix. |
| Golden set sizing | **Tension** | RE: min 50. UPA: 31 + FR expansion. CRO: 8 adversarial. Total 39 < 50. Need reconciliation. |
| Payload schema completeness | **Tension** | RDA wants rts_its_id, rts_its_status, is_authoritative_language, paragraph. KA omits them. Need reconciliation. |
| owner_role indexing | **Minor tension** | KA: non-indexed. RE: indexed. Need decision. |
| Profile-aware fusion tuning | **Tension** | RE: single config v1. UPA: raises as open question. CRO: R8 risk. Need decision on whether single-config is accepted. |

---

## 6. Open Tensions for Phase C

### 6.1 Evaluation threshold stringency

- **Between**: `Retrieval Engineer` and `Compliance Risk Officer` (with `User-Profile Advocate` adding per-profile nuance)
- **What's at issue**: RE proposes nDCG@10 >= 0.70 overall (per-cell min 0.55) and MRR Govern >= 0.80. CRO proposes nDCG@10 >= 0.80 (per-cell min 0.65) and MRR CO/RM >= 0.85. UPA adds per-profile primary metrics (CO precision@1 >= 0.85, RM precision@3 >= 0.80, PO recall@10 >= 0.85) that do not map 1:1 to either RE's or CRO's thresholds.
- **Why it matters for compliance / retrieval / profiles**: If thresholds are too low, a compliance-unacceptable pipeline may ship. If too high, no candidate passes and the first slice is blocked. The gap between RE (0.70) and CRO (0.80) on nDCG@10 is significant — a 10-point difference in threshold could accept or reject the same pipeline.
- **What a resolution would look like**: A single unified evaluation matrix with one threshold per metric per profile-band, agreed by all three lanes. Possibly: CRO's thresholds for Govern band, RE's thresholds as floor for Build/Direct, UPA's per-profile primary metrics as the authoritative per-profile gate.

### 6.2 Payload schema completeness (RDA fields vs KA schema)

- **Between**: `Regulatory Domain Analyst` and `Knowledge Architect`
- **What's at issue**: RDA proposes four fields not in KA's schema: `rts_its_id` (for Level-2 text tracking), `rts_its_status` (draft/adopted/applicable — FM-05 mitigation), `is_authoritative_language` (FINMA DE-authoritative flag), and `paragraph` (sub-article precision). KA's schema has 10 indexed fields that do not include these.
- **Why it matters**: `rts_its_status` is the primary mitigation for FM-05 (stale RTS). Without it, CRO's R5 risk has no structural mitigation. `is_authoritative_language` is needed to flag non-DE FINMA chunks as non-authoritative (RDA's language policy). `paragraph` enables fine-grained DORA citation filtering. All four fields have clear compliance justification but add payload complexity.
- **What a resolution would look like**: KA accepts the four fields (possibly with modified names or as non-indexed informational fields where filtering is not needed) or explicitly rejects each with justification and an alternative mitigation path.

### 6.3 Golden set sizing

- **Between**: `Retrieval Engineer` and `User-Profile Advocate` + `Compliance Risk Officer`
- **What's at issue**: RE requires minimum 50 golden queries. UPA defined 31 + notes FR needs expansion. CRO adds 8 adversarial queries. Combined total is 39, below RE's 50 floor.
- **Why it matters**: An undersized golden set may not have statistical power to detect per-cell (profile × language) regressions, especially for FR (only 2 queries in UPA's set).
- **What a resolution would look like**: UPA expands the set to >= 50 (adding ~11 more queries, particularly FR and adversarial), or RE lowers the floor with justification, or the council agrees that 39 is sufficient for v1 pilot evaluation with commitment to expand for Phase 2 (full corpus).

### 6.4 owner_role: indexed or non-indexed?

- **Between**: `Knowledge Architect` and `Retrieval Engineer`
- **What's at issue**: KA proposes `owner_role` as non-indexed (no query pattern requires it). RE lists it as a keyword payload index.
- **Why it matters**: Minor operational question. Indexing an unused field wastes space marginally; not indexing blocks future filtering without a schema rebuild (though Qdrant allows adding indexes without re-ingestion).
- **What a resolution would look like**: Quick decision in Phase C. Likely resolves to "non-indexed for v1, index later if needed" (KA's position, since Qdrant supports dynamic index creation).

### 6.5 DBSF abstention threshold calibration

- **Between**: `Retrieval Engineer` and `Compliance Risk Officer`
- **What's at issue**: RE proposes DBSF normalised score < 0.45 as the abstention trigger; reranker confidence < 0.55 as low-confidence flag. CRO requires the abstention path for FM-06 mitigation. The threshold 0.45 is analytically proposed but empirically uncalibrated — it depends on query distribution, corpus density, and DBSF weight settings.
- **Why it matters for compliance / retrieval / profiles**: A threshold set too high causes false abstentions (system refuses to answer valid queries), degrading all profiles. Set too low, it fails to catch the silent-wrong-jurisdiction failure mode (FM-03 / R4) that the CRO is guarding against for the Govern band. The Compliance Officer is the profile most at risk if the threshold is wrong.
- **What a resolution would look like**: (a) Accept 0.45 as a provisional starting threshold, document it as "to be calibrated during pilot evaluation", with a re-evaluation trigger if Govern band recall@20 drops below 0.90. Or (b) defer the specific threshold to the evaluation phase and write the design memo with the architectural decision (DBSF + abstention path exists) without the specific number.

### 6.6 Profile-aware fusion weights: single DBSF config vs. band-specific weights

- **Between**: `Retrieval Engineer`, `User-Profile Advocate`, and `Compliance Risk Officer`
- **What's at issue**: RE proposes a single DBSF α=0.6/β=0.4 config for all profiles. UPA asks whether different profiles need different dense/sparse weights. CRO flags this as R8 (fusion weight miscalibration) with medium likelihood and high impact.
- **Why it matters**: Govern band benefits from higher sparse weight (exact citation matching); Direct band benefits from higher dense weight (semantic bridging from business vocabulary). A single config is a compromise.
- **What a resolution would look like**: (a) Accept single config for v1 with mandatory UPA fusion equity test as gate (inter-band delta <= 0.12), and CRO's R8 accepted as residual risk with monitoring. Or (b) define band-specific DBSF weights (e.g., α=0.5/β=0.5 for Govern, α=0.7/β=0.3 for Direct) as a v1 feature. Phase C must decide.

---

## 7. Agreements across all lanes (provisional)

These points received no dissent across all five Phase B proposals. Session 2 should preserve them unless Phase C surfaces a reason to reopen.

1. **BGE-M3** as the embedding model for the first vertical slice — all lanes' requirements are compatible; no lane proposed an alternative.
2. **BGE-M3 native sparse** as primary sparse strategy, with BM25 as documented fallback if ONNX sparse head proves unworkable (R-EMB-01).
3. **DBSF (α=0.6 dense / β=0.4 sparse)** as the fusion strategy for v1 — preferred by both RE and CRO because score-magnitude preservation enables the abstention path (score < 0.45 → low-confidence flag). RRF k=60 retained as evaluation baseline B4. Abstention threshold 0.45 to be calibrated during pilot phase.
4. **Monolingual corpus** (IT or EN) with multilingual queries as the v1 baseline (KA's Option A), with structured path to multilingual companions (Option C) if evaluation reveals unacceptable cross-lingual gaps.
5. **Jurisdiction as hard payload filter** at prefetch stage — never handled by fusion (FM-03 mitigation). All five lanes affirm this.
6. **Dual citation indexing**: regulatory identifiers in chunk body text (for dense+sparse) AND in `article_or_margin` keyword payload field (for exact-match bypass of tokenizer fragility).
7. **obligation_level** as structured payload metadata (`shall`/`should`/`may`/`shall_not`/`should_not`/`narrative`), not inferred from embeddings — the primary structural mitigation for FM-04.
8. **effective_date** as range-filterable datetime in payload — the structural mitigation for FM-05 (temporal validity).
9. **H2-level chunking** with 80–600 token bounds (KA's boundary rule). The e5-large stricter limit (500) is moot if BGE-M3 is confirmed.
10. **CPU-only deployment** for the first slice, with total RAM ~2.3 GB (BGE-M3 + bge-reranker-v2-m3 + Qdrant).
11. **Staged evaluation approach**: synthetic smoke test → pilot corpus → full corpus gate, since the corpus does not yet exist.
12. **Per-profile × per-language stratified evaluation reporting** — no single aggregate number for compliance sign-off.

---

## 8. Session 2 kickoff instructions (for the operator)

### 8.1 Council Console UI inputs

- **Config path**:

  ```
  council-models/compliance-rag-deliberation/council.config.cross-converge.json
  ```

- **Topic** (paste verbatim, including the `Resume from handoff:` preamble):

  ```
  Resume from handoff:
  council-models/compliance-rag-deliberation/council-log/scegliere-l-embedding-multilingua-e-la-strategia-sparse-fusion-per-il-primo-slic-ab7f6ca8/phase-b-handoff.md

  Continue with Phase C (Cross-examine). Use the "Tentative Cross-Lane
  Alignment Table" and "Open Tensions for Phase C" in the handoff as the
  starting point. Run Phase C, Phase D, and the Lens Pass. If a PROFILE_GAP
  is raised in the Lens Pass, run the Gap Focus round; otherwise write
  decision.md.

  Original Session 1 topic for context: Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA x FINMA 2023/1 del RAG di compliance.
  ```

### 8.2 What Session 2 will produce

- `council-log/<session-2-slug>/round-1.md` — Phase C (Cross-examine).
- `council-log/<session-2-slug>/round-2.md` — Phase D (Converge) + Lens Pass appendix.
- `council-log/<session-2-slug>/round-3.md` — Phase E (Gap Focus), only if a PROFILE_GAP was raised.
- `council-log/<session-2-slug>/decision.md` — the design memo (the one analytical artefact of this council).

Session 2's log folder will be **different** from Session 1's (it will be derived from the Session 2 topic slug). The handoff file remains in Session 1's folder.

### 8.3 What to do if Session 2 aborts

If Session 2's Step 0 aborts with `escalation.md` saying the handoff is malformed, verify that this file still contains all sections 1-7 with real content (no un-replaced `{{...}}` placeholders) and that the file path in the topic matches where the file actually lives on disk.
