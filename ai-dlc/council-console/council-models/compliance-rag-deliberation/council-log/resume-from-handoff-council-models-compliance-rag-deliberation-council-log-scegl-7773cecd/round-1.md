# Round 1 — Phase C (Cross-examine) — Scegliere l'embedding multilingua e la strategia sparse + fusion

## Phase Announcement

**Round 1 — Phase C (Cross-examine)**
Scope: Critique the other lanes' Phase B proposals for coherence, feasibility, and compliance impact. State a concrete resolution condition for every OBJECT. APPROVE only when the other lane's proposal is genuinely non-improvable from this critic's vantage.
Votes allowed: OBJECT, APPROVE, ABSTAIN
Exit condition: Every lane-pair has at least one recorded position (OBJECT with resolution condition, or explicit APPROVE). Every tension from the Phase B handoff's "Open Tensions for Phase C" list must be addressed.

**Handoff reference**: `council-log/scegliere-l-embedding-multilingua-e-la-strategia-sparse-fusion-per-il-primo-slic-ab7f6ca8/phase-b-handoff.md`
**Open Tensions carried in**: T6.1 (evaluation thresholds), T6.2 (payload schema completeness), T6.3 (golden set sizing), T6.4 (owner_role indexing), T6.5 (DBSF abstention threshold), T6.6 (profile-aware fusion weights).

---

## Responses

### Regulatory Domain Analyst (Phase C)

**Vote**: OBJECT

**Reasoning**:

The Phase B proposals collectively form a strong foundation, but from a regulatory-domain perspective I identify structural gaps that, if left unresolved, would compromise the system's ability to meet its compliance-first mandate. The most critical gaps concern: (1) the Knowledge Architect's payload schema missing four fields I proposed in Phase B, where at least two — `rts_its_status` and `is_authoritative_language` — are non-negotiable for regulatory correctness; (2) the Retrieval Engineer's evaluation framework lacking any citation-fidelity metric, meaning we could achieve high nDCG while returning the wrong version of a regulation; (3) the User-Profile Advocate's golden set under-exercising the hardest regulatory retrieval scenarios (cross-jurisdictional, normative-force disambiguation, stale-draft filtering); and (4) the Compliance Risk Officer's risk register correctly identifying R5, R3, and R10 but relying on mitigations that are downstream of payload design decisions not yet agreed.

My objections are grounded in specific regulatory structure: DORA's delegated acts (RTS/ITS) have their own lifecycle distinct from the Level 1 text — e.g., RTS on ICT risk management framework under Art. 15 was adopted by Commission Delegated Regulation (EU) 2024/1774 but the underlying Art. 15 itself has been in force since 17 January 2025. Without `rts_its_status` as a filterable field, the system cannot distinguish "Art. 15 requirement (in force)" from "RTS under Art. 15 (adopted, application date pending)" — directly triggering FM-05 (stale/draft content). Similarly, FINMA Circular 2023/1 is authoritative only in German (DE); the IT, FR, and EN versions are convenience translations. A Compliance Officer querying in Italian and receiving a chunk whose citation traces to the IT translation — without a flag that this is non-authoritative — creates a regulatory-reliance risk that no downstream reranker can fix.

**Details**:

#### 1. vs Knowledge Architect — Payload Schema Completeness (T6.2, RDA leads)

**OBJECT O-RDA-1: `rts_its_status` must be added as an indexed payload field.**

DORA's regulatory architecture is layered: Level 1 (Regulation 2022/2554, in force 17 Jan 2025 per Art. 64), Level 2 (RTS/ITS adopted under specific articles — Art. 15, 16, 18, 28(9), 26(11), etc.), Level 3 (ESA guidelines). These layers have independent adoption/application dates. Without `rts_its_status`, a Risk Manager querying "current binding requirements for ICT third-party risk" could retrieve draft RTS provisions alongside in-force Level 1 requirements with no structural distinction. The `effective_date` field alone is insufficient because a procedure chunk may reference multiple regulatory layers.

Acceptable values: `in_force`, `adopted_not_yet_applicable`, `draft`, `withdrawn`, `superseded`.

**Resolution condition**: KA adds `rts_its_status` as an indexed keyword payload field with the enumerated values.

**OBJECT O-RDA-2: `is_authoritative_language` must be added as an indexed boolean payload field.**

FINMA Circular 2023/1 is authoritative only in DE; IT/FR/EN are convenience translations. With a monolingual IT corpus, every FINMA-citing chunk carries non-authoritative citation text. The RE already includes `is_authoritative_language` in their 11 payload indexes. Population rule: `true` for DORA in IT/DE/FR/EN; `true` for FINMA in DE only; `false` for FINMA in IT/FR/EN.

**Resolution condition**: KA adds `is_authoritative_language` as an indexed boolean.

**CONDITIONAL ACCEPT O-RDA-3: `paragraph` — accept deferral to v2.** At H2-level chunking, sub-paragraph disambiguation is unlikely needed. Accept deferral with trigger: add when any `article_or_margin` value appears in >5 chunks or CO precision@1 drops below 0.80.

**CONDITIONAL ACCEPT O-RDA-4: `rts_its_id` — accept deferral to v2.** Combination of `regulation_id` + `article_or_margin` + `rts_its_status` sufficient for v1. Trigger: add when corpus references >1 delegated act under the same parent DORA article.

#### 2. vs Retrieval Engineer

**OBJECT O-RDA-5: Evaluation plan must include a citation-fidelity metric.**

RE's nDCG@k, recall@k, MRR measure relevance but not citation correctness. A system could achieve nDCG@5=0.90 by retrieving topically relevant chunks citing a superseded RTS or non-authoritative translation. Proposed: **citation-correctness@k** — for queries targeting a specific regulatory provision, the retrieved chunk must cite the correct regulation, article/margin, version, and authoritative language.

**Resolution condition**: RE adds citation-correctness@k (k=5 Govern, k=10 others). Threshold Govern >= 0.90.

**On T6.1**: Support CRO's position that Govern-band thresholds must be stricter. Under DORA Art. 5(2), management body bears ultimate responsibility for ICT risk management — incorrect retrieval has board-level consequences. Recommend nDCG@10 >= 0.80 for CO/RM specifically.

**On T6.5**: Abstention threshold 0.45 is arbitrary without calibration. Regulatory consequence is asymmetric: too low = wrong provisions returned (reliance risk); too high = abstention during incident response (DORA Art. 17–19, 4-hour notification window). Recommend band-specific calibration with Govern-band more conservative.

#### 3. vs User-Profile Advocate (T6.3)

**OBJECT O-RDA-6: Golden set must include citation-fidelity, cross-jurisdictional, and normative-force queries.**

Gaps: (a) No queries test whether the system retrieves the correct version of a regulation; (b) no queries test DORA/FINMA disambiguation for overlapping topics (outsourcing: DORA Art. 28–30 vs FINMA Rz. 74–78); (c) no queries test SHALL vs SHOULD distinction (DORA Art. 18(1) mandatory vs Art. 18(3) voluntary classification); (d) FR coverage critically low (2 of 31).

**Resolution condition**: UPA expands by minimum 10 targeted queries: 3 citation-fidelity, 3 cross-jurisdictional, 2 normative-force, 2 additional FR. Total minimum 41.

#### 4. vs Compliance Risk Officer

**OBJECT O-RDA-7: R5/R3/R10 mitigations require structural payload anchors.**

R5 mitigation requires `rts_its_status`. R3 second-layer mitigation requires `is_authoritative_language`. R10 (ghost FINMA 2008/21 citations) requires `rts_its_status: "superseded"` for chunks referencing the old circular.

**Resolution condition**: CRO ties mitigations to specific payload fields. If KA rejects O-RDA-1/O-RDA-2, CRO must re-assess residual risk upward.

---

### Knowledge Architect (Phase C)

**Vote**: OBJECT

**Reasoning**:

I have four substantive concerns spanning three lanes (RDA, RE, CRO) and one conditional approval (UPA). The core tensions are: (1) T6.2 — I accept three of the four RDA fields but with specific indexing distinctions and one rejection; (2) T6.4 — I reverse my position to index `owner_role`; (3) the CRO's stale-margin mitigation exposes a gap in my versioning model that I must own; and (4) the RE's K-values interact with my chunk size range in a way that needs alignment.

**Details**:

#### 1. vs Regulatory Domain Analyst — T6.2 (Payload Schema Completeness)

**1a. `rts_its_id` — ACCEPT, indexed (keyword), nullable.** RDA is correct. Keyword index, cardinality bounded by ~12 RTS + ~5 ITS. Null for FINMA-only or Level 1-only chunks.

**1b. `rts_its_status` — ACCEPT, indexed (keyword), enum `{draft, final, in_force, superseded, withdrawn}`.** Primary FM-05/R5 mitigation. I was wrong to omit it. Cheap index on 5-value enum.

**1c. `is_authoritative_language` — REJECT (with alternative).** A boolean is lossy: for DORA, `true` for all four languages tells the retrieval layer nothing beyond `jurisdiction` + `language`. The only useful case is FINMA (jurisdiction=CH AND language!=de → non-authoritative). This single rule is derivable from two already-indexed fields. Adding a boolean creates consistency risk: if `language` is updated but `is_authoritative_language` is not, silent data integrity violation. **Alternative**: encode the rule in the query layer, not the payload. For Govern-band queries with jurisdiction=CH, boost/filter to language=de.

**Resolution condition**: RDA agrees authoritativeness is a query-layer concern, OR demonstrates a scenario where the derivation from jurisdiction + language fails.

**1d. `paragraph` — ACCEPT, informational (non-indexed).** High cardinality, irregular values. Valuable for citation rendering, not retrieval filtering.

**Updated schema**: 12 indexed fields (original 10 + rts_its_id + rts_its_status), 2 informational (paragraph, and see owner_role below).

#### 2. vs Retrieval Engineer — T6.4 + Chunk/K-value Interaction

**T6.4 — owner_role: I reverse my position. Index it.** The Govern-band audit use case ("all procedures owned by Risk Manager referencing DORA Art. 28") is compelling. Constraint: must be drawn from the 7 canonical profiles, keeping cardinality at 7–8.

**Updated count: 13 indexed fields.**

**Chunk-size interaction**: K1=K2=30, K3=20, K4=5 is compatible with my 150–450 token range. No formal objection. Request clarification on sub-100-token handling — recommend merge-up policy: chunks below 100 tokens concatenated with preceding sibling.

**Sparse compatibility**: BGE-M3 sparse at 150–450 tokens has sufficient term coverage. No conflict.

#### 3. vs User-Profile Advocate — Conditional APPROVE

Multi-audience via single chunk is viable with payload facets (`audience` multi-valued, `obligation_level` enum) + authoring template convention (citation first, then procedural guidance) + reranker profile awareness. Do NOT propose parallel chunks per audience.

**Request**: add ≥ 2 golden queries per band testing "same chunk, different profile" scenario.

#### 4. vs Compliance Risk Officer — OBJECT (Versioning Gap)

**Gap**: When an RTS is superseded, cross-references pointing to the old chunk ID remain stale. Chunk A (in_force procedure) cites now-superseded RTS chunk B. The `rts_its_status` filter catches chunk B directly but not chunk A, which still carries `rts_its_status: in_force` for its own status.

**Proposed 3-layer mitigation**: (1) `rts_its_status` on each chunk, (2) `cross_refs` integrity sweep — batch update when any chunk's status changes, including `target_rts_its_status` in cross_refs array, (3) post-retrieval citation-health warning when a retrieved chunk's cross_refs contains `target_rts_its_status: superseded`.

**Resolution condition**: CRO confirms the 3-layer mitigation adequately addresses R5/FM-05.

---

### Retrieval Engineer (Phase C)

**Vote**: OBJECT

**Reasoning**:

I have four substantive objections spanning all four lanes. Each addresses a coherence gap between the retrieval pipeline and the other lanes' designs. My analysis is grounded in BGE-M3's tokenizer behavior (XLM-RoBERTa SentencePiece/Unigram variant), Qdrant's query planner cost model, and statistical power requirements for per-cell evaluation.

**Details**:

#### 1. vs Knowledge Architect — T6.4 + Clarification

**T6.4: I concede to KA. owner_role should be non-indexed.** No retrieval query filters on it at the Qdrant level. It serves post-retrieval attribution. I withdraw: `owner_role` stored, non-indexed.

**Chunk-size clarification**: KA's 150–450 range is compatible with BGE-M3 sparse. Request: sub-100-token merge policy specification. Very short chunks produce sparse vectors with few non-zero entries, weakening them in DBSF.

#### 2. vs Regulatory Domain Analyst — Sparse Tokenizer Survival

**APPROVE with observation**: Dual citation indexing is operationally sound — semantic search on body + exact-match keyword filter on `article_or_margin`.

**Observation on tokenizer behavior**: BGE-M3 (XLM-RoBERTa tokenizer) decomposes `Art. 8(3)(b)` into character-level tokens with near-zero sparse weight. `Rz. 45` → "Rz" splits. Practical impact: sparse arm contributes negligibly on citation-centric queries; dense must carry the load. The `article_or_margin` keyword filter is the mitigation.

**Resolution condition needed**: RDA confirms canonical normalization function for all 10 identifier patterns before populating `article_or_margin`.

#### 3. vs User-Profile Advocate — T6.1, T6.3, T6.6

**T6.1 — Unified threshold matrix (OBJECT)**:

UPA's per-profile metrics create a fragmented framework. Proposed **3-tier unified matrix**:

**Tier 1 — Hard gates**: Recall@20 global >= 0.90; Recall@20 per cell >= 0.80; MRR Govern >= 0.82.

**Tier 2 — Band quality**: nDCG@10 Govern >= 0.78, Build >= 0.72, Direct >= 0.68. Precision@3 CO >= 0.80, RM >= 0.75.

**Tier 3 — Profile diagnostics** (reported, not gating v1): All UPA per-profile metrics.

Justification for MRR Govern 0.82 vs CRO's 0.85: cross-lingual retrieval introduces ~5–8% nDCG/MRR penalty (MTEB benchmarks, BGE-M3 IT↔DE). 0.85 unrealistic as global Govern minimum with monolingual corpus.

**Resolution condition**: CRO, UPA agree on 3-tier matrix, or CRO provides empirical evidence that 0.85 is achievable cross-lingually.

**T6.3 — Golden set sizing (OBJECT)**: 39 queries insufficient for per-cell significance. Proposed staged approach: Stage 1 (v1 launch): 50 minimum, every band×language cell >= 3 queries, FR minimum 4. Stage 2 (30-day): 100. Stage 3 (90-day): 200+. Priority allocation: FR +4, DE Govern +2, IT Build +2, gap-filling +3.

**Resolution condition**: UPA/CRO agree to staged approach, 50-query v1 minimum, 4 FR minimum.

**T6.6 — Profile-aware fusion (OBJECT)**: Defend single DBSF (α=0.6/β=0.4). Band-specific weights require query routing (error-prone) and 6-parameter tuning on 50 queries (overfitting risk). **Alternative**: band-specific prefetch depth:

| Band | K1 (dense) | K2 (sparse) | K3 (fused) | K4 (reranked) |
|------|-----------|-------------|-----------|---------------|
| Govern | 40 | 40 | 30 | 5 |
| Build | 30 | 30 | 20 | 5 |
| Direct | 25 | 25 | 15 | 5 |

More tolerant of misclassification than weight changes. Reranker handles profile-specific relevance.

**Resolution condition**: UPA confirms band-specific prefetch depth addresses equity concern. CRO confirms wider Govern prefetch mitigates R8.

#### 4. vs Compliance Risk Officer — T6.1, T6.5

**T6.1**: Counter-propose nDCG Govern 0.78 (see above). Accept staged approach: queries below 0.75 flagged for review. Adversarial pass rate >= 75% accepted.

**T6.5 — Abstention threshold (OBJECT)**: 0.45 is a principled starting point, not calibrated. Proposed **calibration protocol**: (1) Pre-launch: run all 50 golden queries, record DBSF score distributions, set threshold at F1-optimal point between relevant/irrelevant, floor 0.30, ceiling 0.60. (2) Add +0.05 for Govern-band (safety margin). (3) Monitor: if abstention >15% for any band over 7 days, trigger review. (4) Fallback: 0.40 if calibration data insufficient.

**Resolution condition**: CRO agrees calibration protocol replaces fixed 0.45, with Govern +0.05 safety margin addressing FM-06.

**R8 mitigation**: Band-specific prefetch depth + reranker re-scoring. Risk of R8 propagating to final K4 is low if K3 is large enough. Wider Govern prefetch ensures this.

**Resolution condition**: CRO acknowledges band-specific prefetch + reranker mitigates R8 for v1, with band-specific weights as v2 optimization if per-band nDCG divergence >0.10.

---

### User-Profile Advocate (Phase C)

**Vote**: OBJECT

**Reasoning**:

The four lane proposals are individually strong, but when examined through the lens of all seven banking profiles, I find four substantive gaps. The core tension is that this system must serve users with fundamentally different needs — a Developer wants implementation hints with minimal regulatory noise, while a Compliance Officer wants exact citations with normative force classification. The current proposals lean toward Govern band, under-serving Build on discoverability and Direct on plain-language accessibility.

**Details**:

#### 1. vs Regulatory Domain Analyst — OBJECT (Citation Noise Asymmetry)

The 11-field citation schema and dual indexing are excellent for Govern band but create a systematic bias. Citation-heavy chunks get sparse-signal boosts (more unique regulatory terms = higher BM25 contribution), advantaging Govern retrieval over Build and Direct on the same corpus.

**Language policy concern**: FINMA DE-authoritative, but Product Owner and Other stakeholder in an Italian-speaking context query in IT. FINMA citations in DE within IT-language chunks create a readability barrier for Direct band.

**Resolution condition**: (a) RDA adds a `citation_density` or `register` indicator usable as soft demotion for Build/Direct queries. (b) Canonical citation format for FINMA includes a gloss-language field for non-DE inline translations.

#### 2. vs Knowledge Architect — OBJECT (Single-Layer Chunk Structure)

H2-level chunking does not address **intra-chunk structure** for multi-audience consumption. A flat narrative paragraph about "ICT incident classification under DORA Art. 18 mapped to FINMA Rz. 78–82" forces all profiles to parse through content not relevant to their intent. QA Tester profile (P2 priority) is most at risk: testers query with observable-behaviour language that may not match narrative register.

**Resolution condition**: KA's authoring template includes a recommended intra-chunk micro-structure: (1) requirement statement (imperative), (2) regulatory basis (canonical citation), (3) implementation note (optional, max 2 sentences). `audience` field must support multi-valued lists.

#### 3. vs Retrieval Engineer — OBJECT (T6.1, T6.3, T6.6)

**T6.1 — Unified threshold matrix**: Proposed 7-row per-profile specification:

| Profile | Primary Metric | Threshold | Secondary | Threshold |
|---------|---------------|-----------|-----------|-----------|
| Compliance Officer | MRR | >= 0.85 | nDCG@10 | >= 0.80 |
| Risk Manager | nDCG@10 | >= 0.80 | Recall@20 | >= 0.90 |
| Software Architect | nDCG@5 | >= 0.75 | MRR | >= 0.70 |
| Developer | MRR | >= 0.75 | nDCG@5 | >= 0.70 |
| QA Tester | Recall@10 | >= 0.80 | nDCG@5 | >= 0.70 |
| Product Owner | nDCG@5 | >= 0.70 | MRR | >= 0.65 |
| Other stakeholder | nDCG@5 | >= 0.65 | MRR | >= 0.60 |

**Resolution condition**: RE and CRO accept this matrix as canonical. Band aggregates derived, not primary.

**T6.3 — Golden set expansion to 53**: Proposed expansion from 31 to 45 standard + 8 CRO adversarial = 53:

| Area | +Queries | Language | Profiles |
|------|----------|----------|----------|
| FR coverage | +4 | FR | CO(2), PO(1), Stakeholder(1) |
| Cross-jurisdictional | +3 | EN/IT/DE | RM(1), CO(1), SA(1) |
| QA Tester depth | +3 | EN(2), IT(1) | QA |
| Adversarial per-profile | +4 | mixed | Dev(1), PO(1), RM(1), QA(1) |

Revised distribution: EN 43%, IT 28%, DE 16%, FR 13%. All profiles >= 5 queries.

**Resolution condition**: Council accepts 53 target with these allocations.

**T6.6 — Single DBSF config**: Accept starting with single config IF equity gate passes (inter-band nDCG delta <= 0.12). If delta exceeds 0.12, band-specific prefetch weights required pre-launch.

**Resolution condition**: RE accepts equity gate. Documented in decision.md Section 2.3.

#### 4. vs Compliance Risk Officer — OBJECT (Adversarial Query Profile Specificity)

AQ-1 through AQ-8 are not tagged to the profile most at risk per failure mode. FM-04 (normative force) is catastrophic for CO but merely confusing for Developer. FM-06 (over-trust) is most dangerous for PO and Stakeholder (lack regulatory expertise to detect errors). Build-band adversarial gap: no queries test Developer/QA failure scenarios.

**Resolution condition**: (a) Each adversarial query tagged with primary at-risk profile and evaluated against that profile's threshold. (b) At least 2 adversarial queries target Build-band scenarios. (c) Reflected in decision.md Section 3.1.

---

### Compliance Risk Officer (Phase C)

**Vote**: OBJECT

**Reasoning**:

I have examined all four lane proposals against the risk register (R1–R10) and the six failure modes (FM-01 through FM-06). While the agreed items represent solid foundations, I identify structural gaps in each lane that, if left unresolved, expose the system to concrete regulatory failures. My objections are not theoretical — each names a scenario, the profiles harmed, and the blast radius.

**Details**:

#### OBJ-CRO-C1: vs RDA — Citation schema documents staleness but does not gate it

**Risk**: R5/FM-05. Scenario: draft RTS chunk scores higher than final due to richer keyword overlap. CO relies on superseded draft in regulatory filing. Blast radius: supervisory finding.

RDA defines `rts_its_status` but does not specify mandatory retrieval-time filter. If optional, the failure persists.

**Resolution condition**: RDA amends to include (a) mandatory default filter `rts_its_status NOT IN ("draft", "superseded")` at retrieval, (b) corpus governance rule for status update SLA after OJ publication.

#### OBJ-CRO-C2: vs RDA — is_authoritative_language without retrieval enforcement is cosmetic

**Risk**: R2/FM-01. Scenario: RM queries FINMA requirements in IT, receives non-authoritative translation without indicator. In FINMA audit, citing translation is a finding.

A boolean in payload is inert without retrieval or generation action. Two gaps: (1) does pipeline boost authoritative-language chunks? (2) does cross-reference from IT chunk to DE-authoritative text exist?

**Resolution condition**: RDA specifies that `is_authoritative_language` must trigger retrieval boost OR generation disclaimer. Design memo mandates one, not optional.

#### OBJ-CRO-C3: vs KA — Missing RDA fields create structural gap for FM-05

**Risk**: R5, R3/FM-05, FM-03. `rts_its_status` is the sole structural mitigation for R5 at retrieval time. Without it, no mechanism to filter superseded content. Without `rts_its_id`, programmatic identification of affected chunks on RTS amendment impossible.

**Resolution condition**: KA incorporates rts_its_id (indexed), rts_its_status (indexed, mandatory), is_authoritative_language (indexed), paragraph (indexed, nullable). Alternative names/nesting acceptable, but information must be present and filterable.

#### OBJ-CRO-C4: vs KA — Cross-reference integrity under regulatory revision

**Risk**: R5, R9/FM-05. Scenario: Procedure chunk P-ICT-003 cross-references DORA Art. 17 chunk UUID-A. New RTS amends Art. 17 timelines; UUID-B ingested. But P-ICT-003 still points to UUID-A. SA designs incident module with wrong SLAs. Blast radius: all seven profiles.

**Resolution condition**: KA specifies one of: (a) reverse-index triggering cross_refs update on supersession, (b) last_verified_date on cross_ref entries, (c) governance process with SLA. Option (c) minimum; (a)/(b) preferred.

#### OBJ-CRO-C5: vs RE — Threshold gap 0.70–0.80 represents concrete harm (T6.1)

**Risk**: R1, R4/FM-04, FM-06. At nDCG@10=0.70, ground-truth most-relevant chunk (e.g., DORA Art. 29 concentration risk) ranked position 4–5 behind general provisions. RM reads top-3, misses specific obligations. At 0.80, ranked position 1–2.

Accept staged approach: nDCG@10 >= 0.70 for v1 IF (a) queries below 0.75 flagged for manual review, (b) mandatory remediation to >= 0.80 within 90 days.

**Resolution condition**: RE accepts (i) 0.80 from v1, or (ii) staged 0.70 → 0.80 with per-query review and 90-day clock.

#### OBJ-CRO-C6: vs RE — Abstention threshold 0.45 uncalibrated (T6.5)

**Risk**: R6, R1/FM-06. Scenario: CO asks nuanced TLPT question; DBSF scores hover at 0.44–0.46; partial answer misleads. 0.45 is a magic number without calibration.

Requirements: (1) 0.45 provisional for development only. (2) Calibration study: >=15 should-abstain queries, tested at 0.35/0.40/0.45/0.50/0.55, targeting Govern FP < 10%. (3) Calibration before any Govern-band user access.

**Resolution condition**: RE commits to calibration protocol: 15 adversarial/OOS queries, 5 thresholds, Govern FP < 10%, before production.

#### OBJ-CRO-C7: vs RE — Single fusion config is R8 risk (T6.6)

**Risk**: R8/FM-03, FM-01. Govern queries are citation-heavy (sparse should contribute more); Build queries are concept-heavy (dense should dominate). Single α=0.6/β=0.4 over-weights dense for Govern.

Do not require band-specific weights at v1. Require: (1) per-band fusion contribution analysis in evaluation, (2) if Govern sparse-decisive fraction > 40%, band-specific config mandatory v1.1.

**Resolution condition**: RE includes per-band fusion contribution analysis. Conditional escalation documented in design memo.

#### OBJ-CRO-C8: vs UPA — Golden set lacks systematic adversarial FM coverage

**Risk**: R1, R3, R6, R8/FM-01–FM-06. The combined golden set needs structured coverage of each failure mode:

| FM | Required adversarial type | Currently covered? |
|----|--------------------------|-------------------|
| FM-01 | IT query for FINMA DE-authoritative content | Partially |
| FM-02 | Query using uncommon regulatory abbreviation | No |
| FM-03 | Query mixing DORA+FINMA obligations | No |
| FM-04 | Query where answer is SHOULD near a SHALL | No |
| FM-05 | Query with draft+final RTS coexisting | Depends on rts_its_status |
| FM-06 | Query outside corpus scope | Partially |

Developer over-trust scenario (R5+R8): Dev queries implementation guidance; underlying Art. 17 reporting timeline amended; Dev trusts stale procedure.

**Resolution condition**: UPA incorporates >= 1 adversarial query per FM (FM-01–FM-06), tagged with target FM and expected system behaviour. Developer over-trust scenario included. Minimum 8 total mapped to all 6 FMs.

---

## Coordinator Synthesis

**Phase exit condition met**: **Yes.** Every lane-pair has at least one recorded position. All six Open Tensions from the handoff (T6.1–T6.6) have been addressed by multiple teammates. All five teammates voted OBJECT with documented resolution conditions.

**REJECT check**: No REJECT votes. Step 2b not triggered.

### Agreements Emerging from Phase C

1. **`rts_its_status`** — indexed, enum-constrained. RDA proposed (O-RDA-1), KA accepts, RE compatible, CRO demands. **Resolved.**
2. **`rts_its_id`** — KA accepts as indexed keyword (nullable). RDA accepts. **Resolved.**
3. **`paragraph`** — KA accepts as informational, non-indexed. RDA accepts compromise. **Resolved.**
4. **Golden set expansion** — all lanes converge on 50+ target. UPA proposes 53, RE requires 50 min, RDA requires +10 targeted. Allocations compatible. **Resolution path clear for Phase D.**
5. **Abstention threshold** — RE and CRO converge on calibration protocol replacing fixed 0.45. Specific protocol parameters need reconciliation. **Resolution path clear.**
6. **Single DBSF config** — all lanes accept single config for v1 with mitigation mechanisms. RE proposes band-specific prefetch depth. UPA requires equity gate. CRO requires contribution analysis. **Resolution path clear.**
7. **Cross-reference lifecycle** — KA proposes 3-layer mitigation (status tracking + integrity sweep + citation-health warning). CRO requested mechanism; KA provided one. **Needs CRO confirmation in Phase D.**

### Outstanding Objections Requiring Phase D Resolution

| # | Objection | Lanes | Core Disagreement |
|---|-----------|-------|-------------------|
| 1 | `is_authoritative_language`: payload field vs query-layer derivation | KA rejects field; RDA/CRO/RE want it | KA argues derivable from jurisdiction+language with less consistency risk; RDA/CRO want structural payload signal |
| 2 | `owner_role` indexing — reversed positions | KA now wants indexed; RE now wants non-indexed | Need single decision |
| 3 | Unified evaluation thresholds (T6.1) | RE: 0.78/0.82; CRO: 0.80 staged; UPA: 7-row matrix | Need single specification reconciling all three |
| 4 | Citation-correctness@k metric (RDA O-RDA-5) | RDA proposes; RE did not directly respond | Need RE position |
| 5 | Citation-noise asymmetry / register indicator (UPA) | UPA wants mechanism; RDA did not respond | Need RDA position or alternative resolution |
| 6 | Intra-chunk micro-structure (UPA) | UPA wants template guidance; KA did not directly address | Need KA position |
| 7 | Mandatory rts_its_status filter (CRO C1) | CRO wants mandatory default; RDA/RE need to accept | Design decision |
| 8 | is_authoritative_language enforcement (CRO C2) | CRO wants retrieval boost or disclaimer | Tied to item 1 above |
| 9 | Canonical normalization of identifier patterns | RE asks RDA to confirm | Corpus governance spec |
| 10 | Adversarial query FM mapping + profile tagging (CRO C8, UPA) | CRO and UPA aligned on need; need specific allocation | Evaluation plan detail |

### Next Phase

**Round 2 — Phase D (Converge).** The Coordinator will present an **Integrated Synthesis** that addresses every Phase C objection listed above with an explicit resolution. Teammates will vote APPROVE, OBJECT, ABSTAIN, or REJECT on the synthesis.
