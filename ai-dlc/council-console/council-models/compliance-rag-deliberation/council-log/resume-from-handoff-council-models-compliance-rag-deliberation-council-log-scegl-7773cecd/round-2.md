# Round 2 — Phase D (Converge) — Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA × FINMA 2023/1

## Phase Announcement

**Round 2 — Phase D (Converge)**
Scope: Coordinator presents an Integrated Synthesis addressing every Phase C objection. Teammates vote on the synthesis as a whole. APPROVE means the synthesis is acceptable from your lane. OBJECT must name what specifically remains unresolved.
Votes allowed: APPROVE, OBJECT, ABSTAIN, REJECT
Exit condition: All non-abstaining votes are APPROVE.

---

## Integrated Synthesis

The Coordinator presents the following Integrated Synthesis addressing all 10 outstanding objections from Phase C Round 1. Each resolution is numbered to match the objection table from the Round 1 Coordinator Synthesis.

### Resolution 1 — `is_authoritative_language`: Compromise

**Decision**: Non-indexed informational field (boolean) + mandatory query-layer derivation + mandatory generation-layer disclaimer.

**Rationale**: KA's argument that the boolean is derivable from `jurisdiction` + `language` (jurisdiction=CH AND language!=de → non-authoritative) is technically correct and avoids the consistency-risk scenario (payload updated on one field but not the other). However, RDA and CRO's compliance concern is legitimate — the authoritativeness signal must exist somewhere in the system, and "derivable" is not "enforced."

**Resolution**:
- `is_authoritative_language` stored as non-indexed informational boolean. Populated at ingestion time using the derivation rule. Serves as documentation and audit evidence that the chunk's authoritative status was assessed.
- **Query layer** (mandatory): For Govern-band queries where jurisdiction=CH, the query pipeline MUST boost DE-language chunks and/or apply a soft penalty to non-DE chunks. Implementation detail deferred, but the design memo mandates the behaviour.
- **Generation layer** (mandatory): When a retrieved chunk has `is_authoritative_language: false`, the generation layer MUST append a disclaimer: "This chunk is based on a non-authoritative translation. The legally binding text is in [authoritative_language_code]." Disclaimer text deferred to implementation, but the requirement is structural.

This satisfies KA (no index, derivable, no consistency risk on retrieval path), RDA (signal exists, enforcement mandated), and CRO (OBJ-CRO-C2 resolved — both retrieval and generation enforcement specified).

### Resolution 2 — `owner_role` indexing

**Decision**: Indexed, keyword, 7-value enum drawn from canonical profiles (Product Owner, Software Architect, Developer, QA Tester, Compliance Officer, Risk Manager, Other stakeholder).

**Rationale**: KA reversed to indexed in Phase C based on the compelling Govern-band audit use case ("show me all procedures owned by Risk Manager referencing DORA Art. 28"). RE reversed to non-indexed. The audit use case is the tiebreaker: a Compliance Officer performing a controls audit needs to filter by owning role. The 7-value enum keeps cardinality minimal (no index bloat). Qdrant keyword index on 7 values is negligible cost.

### Resolution 3 — Unified evaluation thresholds (T6.1)

**Decision**: 3-tier matrix with staged targets.

**Tier 1 — Hard gates (v1 launch blockers)**:
- Recall@20 global >= 0.90
- Recall@20 per band×language cell >= 0.80
- MRR Govern >= 0.82

**Tier 2 — Band quality targets (v1)**:
- nDCG@10: Govern >= 0.78, Build >= 0.72, Direct >= 0.68
- Precision@3: CO >= 0.80, RM >= 0.75
- Citation-correctness@5 Govern >= 0.90

**Tier 3 — Profile diagnostics (reported, not gating v1)**:
- All UPA per-profile metrics reported per evaluation run
- Any query scoring below nDCG@10 = 0.75 flagged for manual review

**90-day mandatory targets**:
- Govern nDCG@10 >= 0.80, MRR >= 0.85
- Build nDCG@10 >= 0.75
- Direct nDCG@10 >= 0.72
- Adversarial pass rate >= 75%

**Rationale**: RE's cross-lingual penalty evidence (~5–8% from MTEB benchmarks, BGE-M3 IT↔DE) makes CRO's 0.80 v1 target unrealistic as a hard gate for a monolingual corpus with multilingual queries. The staged approach (0.78 v1, 0.80 at 90 days) gives the system headroom for calibration while establishing a clear remediation clock. Queries below 0.75 flagged for review addresses CRO's concern that individual query failures are caught even if the aggregate passes.

### Resolution 4 — Citation-correctness@k

**Decision**: Accepted as a new metric, per RDA's O-RDA-5.

- **Definition**: For queries targeting a specific regulatory provision, the retrieved chunk must cite the correct regulation_id, article_or_margin, rts_its_status (must be `in_force` unless query explicitly targets draft/superseded), and authoritative language (for FINMA, must be DE or flagged).
- **Thresholds**: citation-correctness@5 Govern >= 0.90; citation-correctness@10 Build/Direct >= 0.80.
- **Scope**: Applies only to citation-tagged golden queries (queries whose expected result includes a specific regulatory reference). Estimated ~60% of the 53-query golden set.

### Resolution 5 — Citation-noise asymmetry

**Decision**: Resolved via intra-chunk micro-structure + multi-valued audience field + reranker profile awareness. No separate `citation_density` field.

**Rationale**: UPA's concern that citation-heavy chunks systematically advantage Govern retrieval is valid in theory but mitigated by three existing mechanisms: (a) the authoring template's micro-structure (Resolution 6) places implementation notes after citations, making Build-relevant content scannable; (b) `audience` as a multi-valued field allows Build-band queries to prefer chunks tagged for their profile; (c) the reranker (bge-reranker-v2-m3) re-scores based on query-document semantic match, not lexical citation density. Adding a `citation_density` field introduces schema complexity for a problem already addressed by existing mechanisms.

UPA's FINMA DE-in-IT-chunks readability concern is addressed by Resolution 1 (generation-layer disclaimer) and the authoring template convention that inline FINMA citations include a parenthetical Italian gloss where the regulatory term has no standard Italian equivalent.

### Resolution 6 — Intra-chunk micro-structure

**Decision**: Accepted. KA's authoring template includes a recommended intra-chunk convention:

1. **Requirement statement** (imperative voice, 1–2 sentences)
2. **Regulatory basis** (canonical citation in format specified by RDA)
3. **Implementation note** (optional, max 2 sentences, tagged for Build/Direct audiences)

`audience` field supports multi-valued keyword lists (e.g., `["Compliance Officer", "Risk Manager", "Software Architect"]`).

**Rationale**: This addresses UPA's concern about QA Tester discoverability (observable-behaviour language in the requirement statement), Developer implementation hints (implementation note), and CO citation precision (regulatory basis section). Single chunk, multiple audiences, structured for scanability.

### Resolution 7 — Mandatory `rts_its_status` filter

**Decision**: Default retrieval filter `rts_its_status NOT IN ("draft", "superseded")` applied at prefetch stage for all queries. Override requires explicit user action (e.g., research mode toggle for CO investigating regulatory history).

**Corpus governance**: Status update SLA: within 5 business days of Official Journal publication (DORA RTS/ITS) or FINMA circular amendment. Responsible: corpus maintainer role (out of scope for this council, flagged as known unknown).

**Rationale**: CRO's OBJ-CRO-C1 is correct — a payload field without retrieval enforcement is cosmetic. The default filter ensures no user accidentally relies on superseded content. The override mechanism preserves CO's ability to trace regulatory history when needed.

### Resolution 8 — `is_authoritative_language` enforcement

**Decision**: Subsumed by Resolution 1. The query-layer boost for DE-authoritative FINMA chunks + generation-layer disclaimer for non-authoritative chunks constitutes the enforcement CRO required.

### Resolution 9 — Canonical normalization of identifier patterns

**Decision**: RDA mandates a canonical normalization function covering all 10 identifier patterns catalogued in Phase B. The function is specified in the design memo as a corpus governance requirement (not as code).

**Normalization rules** (summary):
- DORA: `Art. {N}({P})({L})` — spaces standardised, parentheses normalised, no trailing periods
- FINMA: `Rz. {N}` or `Rz. {N}.{M}` — "Randziffer" expanded to "Rz.", no leading zeros
- RTS/ITS: `{type} {year}/{number}` — e.g., "RTS 2024/1774"
- Cross-references: `{source_regulation} → {target_regulation} {article}` format

Populated in `article_or_margin` at ingestion time. Sparse arm benefits from consistent tokenization of these canonical forms.

### Resolution 10 — Adversarial query FM mapping + profile tagging

**Decision**: Accepted per CRO's OBJ-CRO-C8 and UPA's alignment.

**Requirements**:
- Minimum 8 adversarial queries, >= 1 per failure mode (FM-01 through FM-06)
- Each adversarial query tagged with: target FM, expected system behaviour (correct retrieval, abstention, or disclaimer), primary at-risk profile
- At least 2 adversarial queries target Build-band scenarios (Developer over-trust per CRO; QA observable-behaviour mismatch per UPA)
- Developer over-trust scenario explicitly included: Dev queries implementation guidance for a procedure whose underlying regulatory reference has been amended
- Adversarial queries evaluated against the at-risk profile's Tier 2 threshold

UPA's expanded set of 53 queries (45 standard + 8 adversarial) meets all requirements: 8 adversarial covering all 6 FMs, 2 Build-band adversarial, all tagged with target FM and at-risk profile.

### Payload Schema — Final (13 indexed + 7 informational)

**Indexed fields** (13):

| # | Field | Type | Cardinality / Notes |
|---|-------|------|---------------------|
| 1 | `language` | keyword | ~4 (IT, DE, FR, EN) |
| 2 | `jurisdiction` | keyword | 2 (EU, CH) |
| 3 | `regulation_id` | keyword | ~5–10 (DORA, FINMA-2023-1, RTS-*, ITS-*) |
| 4 | `article_or_margin` | keyword | ~200–500, canonical normalized |
| 5 | `effective_date` | datetime | Range-filterable |
| 6 | `audience` | keyword (multi-valued) | 7 canonical profiles |
| 7 | `obligation_level` | keyword | 6-value enum: shall, should, may, shall_not, should_not, narrative |
| 8 | `authority_level` | keyword | ~4: level_1, level_2_rts, level_2_its, level_3_guideline |
| 9 | `procedure_id` | keyword | Corpus-bounded |
| 10 | `owner_role` | keyword | 7-value enum from canonical profiles |
| 11 | `rts_its_id` | keyword (nullable) | ~17 (12 RTS + 5 ITS), null for Level 1 / FINMA |
| 12 | `rts_its_status` | keyword | 5-value enum: draft, final, in_force, superseded, withdrawn |
| 13 | `content_hash` | keyword | SHA-256, deduplication |

**Informational fields** (non-indexed, 7):

| # | Field | Type | Purpose |
|---|-------|------|---------|
| 1 | `paragraph` | string (nullable) | Sub-article citation rendering |
| 2 | `is_authoritative_language` | boolean | Audit documentation; derivable from jurisdiction + language |
| 3 | `source_file` | string | Provenance tracking |
| 4 | `heading_path` | string | H1 > H2 breadcrumb |
| 5 | `ingested_at` | datetime | Pipeline audit trail |
| 6 | `cross_refs` | array of objects | `{target_chunk_id, relation_type, target_rts_its_status}` |
| 7 | `title` | string | Chunk display title |

### Qdrant Collection Layout

- **Named vectors**: `dense` (1024-dim, cosine distance), `sparse` (dot product, BGE-M3 native sparse)
- **Quantization**: Scalar INT8 for dense vectors
- **RAM estimate**: ~2.3 GB total (BGE-M3 INT8 ~580 MB + bge-reranker-v2-m3 ~580 MB + Qdrant working set)

### Query Flow

1. **Profile classification** → band assignment (Build / Govern / Direct)
2. **Filter construction**: mandatory `jurisdiction` filter; band-specific additional filters
3. **Dual prefetch**: dense (BGE-M3 1024-dim) and sparse (BGE-M3 native sparse), with band-specific K-values:

| Band | K1 (dense) | K2 (sparse) | K3 (fused) | K4 (reranked) |
|------|-----------|-------------|-----------|---------------|
| Govern | 40 | 40 | 30 | 5 |
| Build | 30 | 30 | 20 | 5 |
| Direct | 25 | 25 | 15 | 5 |

4. **DBSF fusion**: α=0.6 dense / β=0.4 sparse (single config, all bands)
5. **Default filter**: `rts_its_status NOT IN ("draft", "superseded")` unless research-mode override
6. **Abstention check**: calibrated threshold (F1-optimal, floor 0.30 / ceiling 0.60, Govern +0.05 safety margin)
7. **Reranker**: bge-reranker-v2-m3, re-scores top K3 → returns K4
8. **Generation layer**: non-authoritative chunk disclaimer for jurisdiction=CH AND language!=de

### Cross-Reference Lifecycle (3-layer)

1. **Layer 1 — Per-chunk status**: `rts_its_status` on each chunk, updated within 5 business days of regulatory change
2. **Layer 2 — Batch integrity sweep**: When any chunk's status changes to `superseded`, a batch process updates `target_rts_its_status` in `cross_refs` of all chunks referencing the changed chunk
3. **Layer 3 — Citation-health warning**: Post-retrieval, if a retrieved chunk's `cross_refs` contains any entry with `target_rts_its_status: superseded`, a citation-health warning is surfaced to the user

### Abstention Calibration Protocol

1. **Pre-launch**: Run all 53 golden queries + 15 dedicated should-abstain queries. Record DBSF score distributions.
2. **Threshold setting**: F1-optimal point between relevant/irrelevant score distributions. Floor 0.30, ceiling 0.60.
3. **Govern safety margin**: +0.05 added to the calibrated threshold for Govern-band queries.
4. **Validation**: Govern FP (false positive = should-abstain but answered) must be < 10%.
5. **Fallback**: If calibration data insufficient (< 15 should-abstain queries), use provisional 0.40.
6. **Monitoring**: If abstention rate > 15% for any band over 7 days, trigger threshold review.

---

## Responses

### Regulatory Domain Analyst (Phase D)

**Vote**: APPROVE

**Reasoning**:

The Integrated Synthesis addresses all four of my Phase C objections satisfactorily.

O-RDA-1 (`rts_its_status`): Accepted as indexed keyword with the 5-value enum I proposed. The mandatory default retrieval filter (Resolution 7) addresses CRO's enforcement concern and ensures my structural FM-05 mitigation is not cosmetic. The 5-business-day SLA for status updates after OJ publication is reasonable — regulatory adoption timelines are measured in months, not hours.

O-RDA-2 (`is_authoritative_language`): The compromise in Resolution 1 is acceptable. My primary concern was that the authoritativeness signal be enforced, not that it be enforced via a specific mechanism. The non-indexed informational field + mandatory query-layer derivation + mandatory generation-layer disclaimer satisfies the regulatory requirement. The derivation rule (jurisdiction=CH AND language!=de → non-authoritative) is correct and complete for our scope (DORA and FINMA 2023/1 only). KA's consistency-risk argument has merit — a derivation rule has one source of truth, while a boolean has two that can diverge.

O-RDA-5 (citation-correctness@k): Accepted with the thresholds I proposed. Govern >= 0.90 at k=5 ensures that the top-5 results for a regulatory citation query are citing the correct provision, correct version, and correct authoritative language.

O-RDA-6 (golden set expansion): UPA's 53-query set with the allocation I requested (3 citation-fidelity, 3 cross-jurisdictional, 2 normative-force, 2+ FR) is met by the combined standard + adversarial set. The staged expansion to 100 at 30 days and 200+ at 90 days provides the statistical power needed for per-cell significance.

The canonical normalization specification (Resolution 9) covers all 10 identifier patterns I catalogued. The normalization function is a corpus governance requirement — correct. It should not be code in the design memo.

Residual concern (accepted): The `is_authoritative_language` derivation rule is scope-limited to DORA + FINMA 2023/1. If the corpus expands to include other Swiss regulations (e.g., FINMA Circular 2017/1 on corporate governance), the rule may need extension. This is correctly captured as a known unknown.

**Details**: No outstanding objections. The synthesis is coherent from a regulatory-domain perspective.

---

### Knowledge Architect (Phase D)

**Vote**: APPROVE

**Reasoning**:

The synthesis resolves all my Phase C positions and incorporates the compromises I proposed.

**Payload schema**: The final 13 indexed + 7 informational fields represent a clean, maintainable schema. My reversals in Phase C (accepting `rts_its_id` and `rts_its_status` as indexed, reversing `owner_role` to indexed) are correctly reflected. The `is_authoritative_language` compromise (Resolution 1) is the right outcome — I was correct about the consistency risk of an indexed boolean, and RDA/CRO were correct about the need for enforcement. Non-indexed informational + query-layer derivation gives us both.

**Intra-chunk micro-structure** (Resolution 6): The 3-part convention (requirement statement → regulatory basis → implementation note) is compatible with H2-level chunking and does not require structural changes to the chunk boundary logic. It is an authoring template guideline, not a hard schema constraint, which is appropriate for v1.

**Cross-reference lifecycle** (my 3-layer proposal): Accepted without modification. Layer 1 (per-chunk `rts_its_status`) + Layer 2 (batch integrity sweep on status change) + Layer 3 (post-retrieval citation-health warning) provides defence in depth against stale cross-references. CRO's OBJ-CRO-C4 is resolved.

**Chunk size**: The 80–600 token range with sub-100-token merge-up policy is preserved. RE confirmed compatibility with BGE-M3 sparse at this range.

**UUIDv5 deterministic IDs**: Preserved from Phase B. Seed: `{procedure_id}:{heading_path}:{content_hash}`. Enables idempotent re-ingestion.

**Details**: One observation for the known-unknowns section: the 3-layer cross-reference lifecycle assumes a corpus maintainer role exists to execute the batch integrity sweep. This role is out of scope for this council but must be assigned before the corpus is authored.

---

### Retrieval Engineer (Phase D)

**Vote**: APPROVE

**Reasoning**:

The synthesis preserves the retrieval pipeline's core architecture (BGE-M3 dense+sparse, DBSF, band-specific prefetch) while incorporating the compliance-driven additions from other lanes.

**Evaluation thresholds** (Resolution 3): The 3-tier matrix is the right framework. Tier 1 hard gates (Recall@20 >= 0.90, MRR Govern >= 0.82) are achievable. Tier 2 band targets (nDCG@10 Govern >= 0.78) reflect the cross-lingual penalty I documented. The staged 90-day target of 0.80 gives us a calibration runway. The compromise between my 0.78 and CRO's 0.80 is principled — 0.78 is the empirically defensible v1 floor, 0.80 is the compliance-grade target.

**Citation-correctness@k** (Resolution 4): Accepted. This is a legitimate gap in my Phase B evaluation plan. The metric is well-defined and testable. The scope limitation (only citation-tagged queries) prevents it from distorting the overall evaluation.

**Band-specific prefetch depth**: Preserved from my Phase C proposal. Govern K1=K2=40 ensures wider recall before fusion and reranking. The equity gate (<= 0.12 inter-band nDCG delta) is reasonable and testable.

**Abstention calibration protocol**: My Phase C proposal accepted with CRO's additions (Govern +0.05, FP < 10%). The F1-optimal approach is statistically sound. The floor/ceiling bounds (0.30–0.60) prevent pathological calibration outcomes.

**Single DBSF config**: Preserved. CRO's conditional escalation (band-specific weights mandatory at v1.1 if Govern sparse-decisive fraction > 40%) is a reasonable safety valve. The per-band fusion contribution analysis is a standard evaluation output — no additional implementation cost.

**Payload indexing**: 13 indexed fields is within Qdrant's comfortable range. The `owner_role` index reversal (I conceded to KA's position in Phase C, now confirmed) adds one 7-value keyword index — negligible cost.

**Details**: ONNX sparse head viability (R-EMB-01 from Phase B) remains an implementation risk, not a design risk. The BM25 fallback path is documented. No design-level objection.

---

### User-Profile Advocate (Phase D)

**Vote**: APPROVE

**Reasoning**:

The synthesis addresses all four of my Phase C objections and preserves the multi-audience design principle across all seven profiles.

**Citation-noise asymmetry** (Resolution 5): The combination of intra-chunk micro-structure + multi-valued `audience` field + reranker profile awareness resolves my concern without adding schema complexity. The authoring template's micro-structure convention (Resolution 6) ensures Build-band users can scan past citation blocks to find implementation guidance. The FINMA DE-in-IT-chunks readability concern is addressed by the generation-layer disclaimer (Resolution 1) and the authoring convention for parenthetical Italian glosses.

**Intra-chunk micro-structure** (Resolution 6): Exactly what I proposed. The 3-part convention gives QA Testers the imperative requirement statements they search for, Developers the implementation notes, and CO/RM the regulatory basis — all in a single chunk. The multi-valued `audience` field allows retrieval to be profile-sensitive without duplicating chunks.

**Evaluation thresholds** (Resolution 3): The 3-tier matrix subsumes my per-profile specification. Tier 1 and Tier 2 set the binding gates; Tier 3 reports my full per-profile matrix without making it a v1 blocker. This is pragmatic — we cannot set 7×4 per-profile×language hard gates on a 53-query golden set. As the set grows to 200+, Tier 3 metrics gain statistical power to become Tier 2 gates.

**Golden set** (53 queries): The allocation meets all my requirements: FR coverage expanded to ~13%, all profiles >= 5 queries, 8 adversarial queries covering all 6 FMs with profile tagging. The staged expansion plan (100 at 30 days, 200+ at 90 days) ensures we reach per-cell statistical significance.

**Equity gate** (Resolution — single DBSF config): The inter-band nDCG delta <= 0.12 is preserved as a pre-launch gate. If the gate fails, band-specific prefetch tuning is the first lever (already defined); band-specific weights are the escalation.

**Details**: All seven profiles are adequately served by the synthesis. Direct-band profiles (PO, Stakeholder) benefit from the higher dense weight (α=0.6) and the implementation note in the authoring template. Build-band profiles benefit from `audience` filtering and the micro-structure convention. Govern-band profiles benefit from wider prefetch, stricter thresholds, and the mandatory `rts_its_status` filter.

---

### Compliance Risk Officer (Phase D)

**Vote**: APPROVE

**Reasoning**:

The synthesis addresses all eight of my Phase C objections (OBJ-CRO-C1 through OBJ-CRO-C8) with concrete, enforceable mechanisms. I have verified each resolution against the risk register (R1–R10) and failure modes (FM-01–FM-06).

**OBJ-CRO-C1** (rts_its_status enforcement): Resolution 7 specifies a mandatory default filter and a corpus governance SLA. This is no longer cosmetic — it is a structural gate. R5/FM-05 mitigated.

**OBJ-CRO-C2** (is_authoritative_language enforcement): Resolution 1 + Resolution 8 specify both retrieval-layer and generation-layer enforcement. The query-layer boost for DE FINMA chunks prevents non-authoritative translations from outranking authoritative text. The generation-layer disclaimer ensures users are informed. R2/FM-01 mitigated for FINMA scope.

**OBJ-CRO-C3** (KA missing fields): Fully resolved. `rts_its_id` (indexed), `rts_its_status` (indexed, mandatory), `is_authoritative_language` (informational), `paragraph` (informational) — all present in the final schema.

**OBJ-CRO-C4** (cross-reference integrity): KA's 3-layer mitigation (per-chunk status + batch integrity sweep + citation-health warning) is adequate for v1. The batch sweep triggered by status change is the key mechanism — it propagates supersession to referencing chunks. R5/R9 mitigated.

**OBJ-CRO-C5** (threshold gap): The staged approach (0.78 v1, 0.80 at 90 days) with per-query flagging below 0.75 is a pragmatic compromise. RE's cross-lingual penalty evidence justified the v1 floor. The 90-day mandatory remediation to 0.80 is binding. R1/R4 mitigated.

**OBJ-CRO-C6** (abstention calibration): The calibration protocol replaces the arbitrary 0.45 with a principled F1-optimal threshold. The Govern +0.05 safety margin and FP < 10% requirement protect the Govern band. R6/FM-06 mitigated.

**OBJ-CRO-C7** (single fusion config / R8): Band-specific prefetch depth + per-band contribution analysis + conditional escalation (band-specific weights if sparse-decisive fraction > 40%) collectively mitigate R8. Residual risk accepted: single config is a v1 simplification; the escalation path is documented.

**OBJ-CRO-C8** (adversarial FM coverage): 8 adversarial queries covering FM-01–FM-06, tagged with target FM and at-risk profile, with 2 Build-band scenarios. Developer over-trust scenario explicitly included. R1/R3/R6/R8 coverage confirmed.

**Risk register update**: All 10 risks (R1–R10) have structural mitigations in the synthesis. R8 (fusion miscalibration) and R6 (reranker over-confidence) carry the highest accepted residual risk. R9 (PII leakage) mitigation depends on corpus authoring rules outside this council's scope — flagged as known unknown.

**Details**: The synthesis passes my compliance review. No residual objections.

---

## Coordinator Synthesis — Phase D

**Phase exit condition met**: **Yes.** All 5 non-abstaining participants voted APPROVE.

**REJECT check**: No REJECT votes. Step 2b not triggered.

**Consensus**: **Achieved.** Unanimous APPROVE (5/5).

**Agreements**: All 10 outstanding objections from Phase C resolved. The Integrated Synthesis is accepted as the basis for `decision.md`.

**Outstanding objections / gaps**: None.

**Next step**: Lens Pass (mandatory post-consensus, before writing decision.md).

---

## Lens Pass Appendix

The Coordinator walks the Integrated Synthesis through three bands. For each band, all five teammates are invited to raise PROFILE_GAP if any profile within that band is under-served by the synthesis.

Votes allowed: APPROVE, PROFILE_GAP, ABSTAIN

### Band 1 — Build (Software Architect, Developer, QA Tester)

#### Regulatory Domain Analyst — Build Band

**Vote**: APPROVE

The synthesis serves Build-band profiles through: (a) dual citation indexing ensures Architect's capability-mapping queries hit the right regulatory provisions; (b) `audience` multi-valued field allows Build-specific filtering; (c) intra-chunk micro-structure places implementation notes after regulatory basis, matching Developer scan patterns; (d) canonical normalization ensures Developer queries for specific articles retrieve correctly; (e) QA Tester benefits from imperative requirement statements in the micro-structure convention. No PROFILE_GAP.

#### Knowledge Architect — Build Band

**Vote**: APPROVE

Build profiles are served by: (a) H2-level chunking at 80–600 tokens is the right granularity for implementation-oriented queries — not too coarse (entire procedure sections) nor too fine (individual sentences); (b) heading_path breadcrumb supports navigation from search result to procedural context; (c) micro-structure convention with implementation notes directly addresses Developer and QA Tester information needs; (d) `owner_role` indexed field supports Architect's "which procedures does my role own" queries. No PROFILE_GAP.

#### Retrieval Engineer — Build Band

**Vote**: APPROVE

Build band retrieval is well-configured: (a) K1=K2=30 prefetch depth provides adequate recall for concept-heavy queries; (b) α=0.6 dense weighting advantages the semantic matching that Build profiles rely on (implementation concepts, not regulatory identifiers); (c) nDCG@10 >= 0.72 is achievable and appropriate for Build; (d) 2 adversarial queries target Build-band failure scenarios (Developer over-trust, QA observable-behaviour mismatch). No PROFILE_GAP.

#### User-Profile Advocate — Build Band

**Vote**: APPROVE

All three Build profiles are specifically addressed: Software Architect (capability-mapping queries in EN, `audience` filtering, Tier 2 diagnostics), Developer (MRR-focused, implementation notes in micro-structure, over-trust adversarial scenario), QA Tester (Recall@10 focus, imperative requirement statements, observable-behaviour adversarial query). Each profile has >= 5 golden queries. The equity gate (<= 0.12 inter-band delta) ensures Build is not systematically disadvantaged relative to Govern. No PROFILE_GAP.

#### Compliance Risk Officer — Build Band

**Vote**: APPROVE

Build profiles face residual risk from R5 (stale RTS affecting implementation guidance) and R8 (fusion miscalibration under-serving concept queries). Both are mitigated: R5 by mandatory `rts_its_status` filter + 3-layer cross-reference lifecycle; R8 by band-specific prefetch depth + equity gate + conditional escalation. The Developer over-trust adversarial scenario (Dev queries stale procedure) is explicitly in the golden set. No PROFILE_GAP.

---

### Band 2 — Govern (Compliance Officer, Risk Manager)

#### Regulatory Domain Analyst — Govern Band

**Vote**: APPROVE

Govern band is the strongest-served by this synthesis: (a) `rts_its_status` indexed with mandatory retrieval filter prevents stale RTS exposure; (b) `is_authoritative_language` with query-layer enforcement and generation-layer disclaimer protects against non-authoritative FINMA translations; (c) `obligation_level` payload field enables SHALL/SHOULD disambiguation; (d) citation-correctness@5 >= 0.90 is the correct threshold for CO/RM citation-critical queries; (e) wider prefetch (K1=K2=40) ensures no relevant regulatory provision is missed; (f) canonical normalization of all 10 identifier patterns supports exact-match retrieval via `article_or_margin`. No PROFILE_GAP.

#### Knowledge Architect — Govern Band

**Vote**: APPROVE

Govern profiles are served by: (a) 3-layer cross-reference lifecycle ensures cross-refs remain current — critical for CO tracing regulatory requirements through procedures; (b) `rts_its_id` + `rts_its_status` enable precise Level 2 text tracking; (c) `effective_date` range filtering supports RM's temporal-validity queries; (d) UUIDv5 deterministic IDs provide audit-trail integrity. No PROFILE_GAP.

#### Retrieval Engineer — Govern Band

**Vote**: APPROVE

Govern band has the most protective retrieval configuration: (a) widest prefetch (40/40/30/5) maximises recall before fusion; (b) MRR >= 0.82 hard gate ensures top-ranked result is correct; (c) Govern +0.05 abstention safety margin reduces false-positive answers; (d) nDCG@10 >= 0.78 with 90-day target of 0.80 provides a calibration ramp. Citation-correctness@5 >= 0.90 adds a dimension my original evaluation plan lacked. No PROFILE_GAP.

#### User-Profile Advocate — Govern Band

**Vote**: APPROVE

Both Govern profiles are specifically served: Compliance Officer (precision@3 >= 0.80, citation-correctness@5 >= 0.90, is_authoritative_language enforcement, P1 priority weighting), Risk Manager (nDCG@10 Govern >= 0.78, wider prefetch, rts_its_status filter, R5 mitigation). Golden set includes cross-jurisdictional queries (DORA Art. 28–30 vs FINMA Rz. 74–78), normative-force queries (SHALL vs SHOULD), and citation-fidelity queries — all critical for Govern. No PROFILE_GAP.

#### Compliance Risk Officer — Govern Band

**Vote**: APPROVE

The Govern band is the band I scrutinise most closely, and the synthesis passes. Every risk in the register (R1–R10) that affects CO or RM has a structural mitigation anchored in the payload schema, retrieval pipeline, or evaluation framework. The three most critical: R1 (obligation hallucination) mitigated by `obligation_level` + citation-correctness@k; R5 (stale RTS) mitigated by `rts_its_status` + mandatory filter + 3-layer lifecycle; R6 (over-confidence) mitigated by calibrated abstention + Govern +0.05. Residual risk on R6 and R8 is accepted with monitoring triggers. No PROFILE_GAP.

---

### Band 3 — Direct (Product Owner, Other stakeholder / domain expert)

#### Regulatory Domain Analyst — Direct Band

**Vote**: APPROVE

Direct-band profiles query in business language, not regulatory terminology. The synthesis serves them through: (a) dense-dominant retrieval (α=0.6) captures semantic intent even when queries lack regulatory identifiers; (b) the generation-layer disclaimer for non-authoritative FINMA content protects non-specialist users from unknowing reliance on translations; (c) `obligation_level` in the micro-structure's requirement statement translates regulatory force into plain imperative language. No PROFILE_GAP.

#### Knowledge Architect — Direct Band

**Vote**: APPROVE

Direct profiles are served by: (a) micro-structure convention with implementation notes provides business-language context; (b) `audience` multi-valued field allows tagging chunks for "Product Owner" and "Other stakeholder" alongside technical audiences; (c) heading_path breadcrumb helps non-specialist users navigate from a search result to the broader procedural context. No PROFILE_GAP.

#### Retrieval Engineer — Direct Band

**Vote**: APPROVE

Direct band configuration (K1=K2=25, K3=15, K4=5) is leaner but appropriate — Direct queries are typically broader and benefit more from precise reranking than from wide recall. nDCG@10 >= 0.68 is achievable. The equity gate ensures Direct is not systematically neglected. No PROFILE_GAP.

#### User-Profile Advocate — Direct Band

**Vote**: APPROVE

Product Owner is P1 priority — correctly reflected in the Tier 2 metrics and golden set allocation (>= 5 queries). Other stakeholder / domain expert has >= 5 queries including plain-language business questions and audit scenarios. The FR coverage expansion (13% of golden set) serves the stakeholder profile that is most likely to query in French (Swiss-context domain experts). The generation-layer disclaimer for non-authoritative content is especially important for Direct band, who lack the regulatory expertise to independently verify citation correctness. No PROFILE_GAP.

#### Compliance Risk Officer — Direct Band

**Vote**: APPROVE

Direct-band residual risk is dominated by FM-06 (over-trust) — non-specialist users are most vulnerable to treating retrieval output as authoritative. The calibrated abstention protocol + generation-layer disclaimer for non-authoritative content + mandatory `rts_its_status` filter collectively mitigate this. R9 (PII) is relevant for stakeholder queries in audit contexts — the corpus authoring rules (PII exclusion at authoring time, pre-ingestion scan) are the correct mitigation layer. No PROFILE_GAP.

---

### Lens Pass Outcome

**Band 1 — Build**: APPROVE × 5. No PROFILE_GAP.
**Band 2 — Govern**: APPROVE × 5. No PROFILE_GAP.
**Band 3 — Direct**: APPROVE × 5. No PROFILE_GAP.

**Lens Pass result**: **Clean pass.** No PROFILE_GAP raised. Phase E (Gap Focus) is not required.

**Next step**: Write `decision.md` — the design memo.
