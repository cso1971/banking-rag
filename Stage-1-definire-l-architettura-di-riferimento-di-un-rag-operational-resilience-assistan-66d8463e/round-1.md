# Round 1 — Phase A (Frame) — Architettura di riferimento RAG operational-resilience-assistant DORA × FINMA 2023/1

## Phase Announcement

**Round 1 — Phase A (Frame)**
Scope: Each agent reformulates the problem from their lane and lists known unknowns. No proposals, no cross-critique, no consensus check.
Votes allowed: PROPOSE (framing only), ABSTAIN, REJECT
Exit condition: Every agent has published their framing; Coordinator publishes a consolidated problem frame.

---

## Responses

### Regulatory Domain Analyst (Phase A)

**Vote**: PROPOSE

**Reasoning**:

The council topic asks us to define the reference architecture for a RAG operational-resilience assistant covering DORA (Reg. UE 2022/2554) and FINMA Circ. 2023/1. From the regulatory domain lane, the first task is to map the precise regulatory perimeter — which articles, which margin numbers, which Level 2 acts, and which cross-reference paths are in play — and to surface the known unknowns that will constrain every downstream design choice (chunking, payload schema, golden queries, risk register).

The regulatory landscape for this RAG is not a flat document set. It is a layered authority hierarchy (EU regulation > delegated/implementing acts > Swiss federal law > FINMA ordinances > FINMA circulars > internal procedures) operating across two jurisdictions (EU and CH) in four working languages (IT, DE, FR, EN), with distinct authoritative-language rules (DORA: all 24 EU languages equally authentic; FINMA 2023/1: DE authoritative, FR/IT/EN are non-authoritative translations). This layering is the source of most of the design complexity.

**Details**:

#### 1. DORA regulatory perimeter for an operational resilience assistant

| Capo | Articles | Subject matter | Relevance to RAG scope |
|------|----------|---------------|----------------------|
| **I** | Art. 1-4 | Scope, definitions (Art. 3), proportionality (Art. 4) | Foundation: defines "ICT risk" (Art. 3(5)), "ICT-related incident" (Art. 3(8)), "major ICT-related incident" (Art. 3(9)), "critical or important function" (Art. 3(22)). Every chunk that uses these terms must align with these definitions. |
| **II** | Art. 5-16 | ICT risk management framework | Core pillar. Art. 5 (governance), Art. 6 (framework), Art. 7 (systems/protocols/tools), Art. 8 (identification), Art. 9 (protection/prevention), Art. 10 (detection), Art. 11 (response/recovery), Art. 12 (backup/restoration), Art. 13 (learning/evolving), Art. 14 (communication), Art. 15-16 (simplified for smaller entities). |
| **III** | Art. 17-23 | ICT-related incident management, classification, reporting | Art. 17 (incident management process), Art. 18 (classification — RTS specifies thresholds), Art. 19-20 (reporting — ITS defines templates), Art. 21-23 (supervisory feedback, centralisation, voluntary notification). |
| **IV** | Art. 24-27 | Digital operational resilience testing | Art. 24 (general requirements), Art. 25 (testing of ICT tools/systems), Art. 26-27 (TLPT under strict conditions — RTS specifies methodology). |
| **V** | Art. 28-44 | ICT third-party risk management | Art. 28 (general principles, register of information — ITS specifies structure), Art. 29 (preliminary assessment), Art. 30 (key contractual provisions), Art. 31-44 (oversight framework for critical ICT TPPs). |
| **VI** | Art. 45 | Information-sharing arrangements | Voluntary cyber threat intelligence sharing. Lower priority for v1. |

Capi VII-VIII (Art. 46-64) cover competent authorities, delegated acts, and transitional provisions. Procedurally relevant (Art. 64: application date 17 January 2025) but do not generate corpus content directly.

#### 2. FINMA 2023/1 regulatory perimeter

| Thematic block (DE) | Indicative Rz. range | Subject matter | DORA cross-reference |
|---------------------|---------------------|---------------|---------------------|
| Geltungsbereich und Grundsätze | Rz. 1-10 (approx.) | Scope, principles, proportionality | DORA Art. 1-4 |
| Governance des operationellen Risikos | Rz. 11-25 (approx.) | Board/senior management, three lines of defence, risk appetite | DORA Art. 5 |
| IKT-Risikomanagement | Rz. 26-60 (approx.) | ICT risk framework, identification, protection, detection, response | DORA Capo II (Art. 5-16) |
| Cyberrisiko | Rz. 61-80 (approx.) | Cyber risk identification, protection, detection, incident handling | DORA Capo II + III overlap |
| Umgang mit kritischen Daten | Rz. 81-95 (approx.) | Critical data identification, classification, protection | No direct DORA equivalent |
| Betriebliche Kontinuität (BCM) | Rz. 96-120 (approx.) | Business continuity, disaster recovery, crisis management | DORA Art. 11-12 |
| Management der operationellen Widerstandsfähigkeit | Rz. 121-145 (approx.) | Resilience mapping, impact tolerance, scenario testing | DORA Capo IV (Art. 24-27) |
| Auslagerung | Rz. 146-180 (approx.) | Outsourcing due diligence, contractual requirements, monitoring | DORA Capo V (Art. 28-44) |

**Caveat**: Rz. ranges are indicative and must be verified against the current published version on finma.ch.

#### 3. Cross-reference topology

**Overlaps** (same topic, different framing): ICT risk management (DORA Art. 5-16 ↔ FINMA Rz. 26-60), incident management (DORA Art. 17-23 ↔ FINMA Rz. 61-80), third-party risk (DORA Art. 28-44 ↔ FINMA Rz. 146-180).

**Gaps**: DORA TLPT (Art. 26-27) has no FINMA equivalent at same specificity. FINMA "Umgang mit kritischen Daten" (Rz. 81-95) has no DORA standalone equivalent. FINMA impact-tolerance methodology is more specific than DORA's umbrella approach.

**Divergences**: Incident reporting timelines differ (DORA: 4h/72h/1mo; FINMA: ad-hoc). FINMA "Auslagerung" is broader than DORA "ICT third-party service provider" (Art. 3(19)).

#### 4. Language and authority precedence

| Dimension | DORA | FINMA 2023/1 | Implication for RAG |
|-----------|------|-------------|-------------------|
| Authoritative language | All 24 EU languages equally authentic | DE only | Must carry `language` field; flag non-authoritative FINMA translations |
| Normative verbs | "shall"/"must"/"should"/"may" in EN; equivalents in IT/DE/FR | "muss"/"hat"/"sollte"/"kann" | `obligation_level` payload field essential |
| RTS/ITS status | Level 2 texts may be draft, adopted, or in force | Not applicable | Corpus must distinguish RTS/ITS status |
| Effective dates | DORA: 17 Jan 2025; some RTS later | FINMA 2023/1: 1 Jan 2024, with transitions | `effective_date` must be per-chunk |

#### 5. Known unknowns

1. Exact FINMA 2023/1 Rz. numbering — hardcoding risks breakage on renumbering.
2. RTS/ITS adoption status as of RAG target date — support "as-of-date" queries for RTS status?
3. Dual-regulation scoping — target entity type not specified (Swiss bank with EU exposure, purely Swiss, EU bank in Switzerland).
4. FINMA Circ. 2018/3 (Outsourcing) interaction — in scope for v1?
5. DORA recitals (Considerando) — searchable in RAG? Need distinct `authority_level`.
6. Language policy gap — procedures in EN/IT but FINMA DE-authoritative.
7. Proportionality tiers (DORA Art. 4, FINMA Rz. ~5-8) — `proportionality_tier` payload field?
8. Cross-reference directionality — who validates bidirectional integrity?
9. SHALL vs SHOULD calibration across frameworks — `obligation_level` enum for both.
10. Seven-profile depth variation — same chunk must serve PO (high-level) and Compliance Officer (exact citations).

---

### Knowledge Architect (Phase A)

**Vote**: PROPOSE

**Reasoning**:

From a knowledge-representation perspective, the problem at the centre of this council is: **how to structure, chunk, annotate, cross-reference, version, and deterministically identify a corpus of internal banking procedures so that hybrid multilingual retrieval on Qdrant can serve seven distinct professional profiles with full compliance traceability**.

The corpus is not scraped — it is *authored*. This is both an advantage (we control the template, the metadata, the granularity) and a constraint (every design decision we take here becomes an authoring mandate that real banking professionals must follow). The corpus is markdown-only, with frontmatter and per-chunk footer metadata, and every chunk must carry enough context and citations to be actionable standalone.

The regulatory landscape adds a second layer: chunks reference DORA articles and FINMA margin numbers. These references must be stable, canonical, and traversable — both as inline text cites for readability and as structured `cross_refs` payload entries for programmatic traversal. When DORA RTS are adopted or FINMA margins are renumbered, the cross-reference model must degrade gracefully, not silently serve stale links.

The Qdrant payload schema is the bridge between the authored corpus and the retrieval pipeline. It must support compliance-specific filters (jurisdiction, authority_level, obligation_level, effective_date range), audience filters, and language filters — all as indexed fields.

Deterministic IDs via UUIDv5 (seeded on `procedure_id` + `heading_path` + `language` + `version`) ensure idempotent re-ingestion, but structural changes (renaming an H2 heading) break chunk identity. A renaming/migration policy is required.

Versioning is two-dimensional: procedure versions (internal governance) and regulation versions (external legislative change). Both create new chunks with new `effective_date` values; old chunks must remain queryable for as-of-date semantics.

**Details**:

#### Problem restatement (knowledge-representation lane)

Design the knowledge layer for a banking compliance RAG whose corpus is:
- **Authored** (not scraped), markdown-only, sourced from internal procedures referencing DORA and FINMA 2023/1.
- **Chunked at H2 level** (H3 folds into parent H2), each chunk self-contained with inline citations and footer metadata.
- **Annotated** with a Qdrant payload schema rich enough for compliance filters.
- **Cross-referenced** via soft cites (inline text) and explicit `cross_refs` edges (structured payload entries).
- **Versioned** along two axes: procedure version (internal) and regulation version (external).
- **Deterministically identified** via UUIDv5 for idempotent ingestion.
- **Multilingual** in query (IT/DE/FR/EN) even if the corpus starts monolingual.

#### Known unknowns

1. **Procedure authoring template**: deliberation output or given? If our output: minimum/maximum chunk size, footer metadata human-authored vs generated, `audience` field per-chunk or inherited from frontmatter.
2. **Regulatory text ingestion**: reference-only (cheaper, no IP issues, but cannot answer "What does DORA Art. 11 say?" directly) vs also chunked (direct regulatory queries possible, but needs separate template and authority_level distinction).
3. **Language policy**: monolingual EN + multilingual query (sparse retrieval drops for non-EN); per-language authored (expensive); hybrid with machine-translated companions (translation-drift risk).
4. **Chunk boundary challenges**: long regulatory cross-reference lists may exceed token limits; compliance control matrices don't chunk well at H2; `obligation_level` per-chunk vs per-statement; context loss at chunk boundaries for intra-procedure references.
5. **Cross-reference integrity under regulatory updates**: stale citations when RTS are adopted; FINMA Rz. renumbering breaks inline cites; bidirectional edge maintenance.
6. **UUIDv5 seed and renaming policy**: heading renames create orphan UUIDs; should `effective_date` be in the seed?; fixed namespace UUID must be agreed.
7. **Payload schema completeness vs index cost**: 9+ indexed fields; should `obligation_level` be indexed?; should `cross_refs.target_id` be indexed for reverse lookups?
8. **Corpus snapshot and reproducibility**: git-tagging + Qdrant collection aliases sufficient for audit trail?; as-of-date queries from `effective_date` filters alone?

#### Design tensions

| Tension | Poles | Impact |
|---------|-------|--------|
| Chunk self-containment vs. chunk size | More context = larger chunks = token-limit issues | Embedding quality, retrieval precision |
| Authoring simplicity vs. metadata richness | More footer fields = better filtering but higher authoring burden | Adoption by banking professionals |
| Reference-only regulatory text vs. chunked ingestion | Cheaper/cleaner vs. direct regulatory query capability | Scope of answerable queries |
| Monolingual corpus vs. multilingual corpus | Lower cost vs. better sparse recall across languages | Equity across profiles |
| Deterministic IDs vs. structural flexibility | Stable IDs vs. heading renames break identity | Corpus maintenance cost |
| Payload index breadth vs. RAM cost | More indexes = richer filtering vs. higher memory | Scalability |

---

### Retrieval Engineer (Phase A)

**Vote**: PROPOSE

**Reasoning**:

From the retrieval-engineering lane, the core problem is: **design a multilingual hybrid-search pipeline on Qdrant that reliably surfaces the right internal-procedure chunks — authored in markdown, carrying compliance metadata — for seven distinct banking profiles querying in up to four languages (IT, DE, FR, EN), with traceable citations to DORA articles and FINMA 2023/1 margin numbers.**

Three properties make this retrieval problem distinctive:

1. **Compliance-critical ranking**: a missed chunk is not merely degraded UX — it is a potential regulatory gap. recall@k matters more than typical RAG; for Compliance Officer and Risk Manager queries, MRR on the first authoritative citation is the headline metric.

2. **Multilingual asymmetry**: DORA exists in IT/DE/FR/EN (equally authentic); FINMA 2023/1 is authoritative in DE only. Dense multilingual embeddings handle cross-lingual well, but sparse retrieval sees a sharp performance drop when query language differs from corpus language. This asymmetry between dense and sparse score distributions is the central fusion design challenge.

3. **Payload-filtered hybrid search**: seven profiles × two jurisdictions × multiple authority levels × effective-date ranges create a combinatorial filter space. Aggressive filtering on small corpora can starve the candidate pool.

**Details**:

#### Problem restatement

Design the retrieval pipeline for an operational-resilience assistant covering DORA and FINMA 2023/1:
- Ingest a markdown corpus of internal banking procedures (chunked at H2 level), each chunk with structured metadata.
- Index each chunk with at least one dense vector and one sparse vector in Qdrant, using named vectors.
- Support hybrid search with server-side fusion (RRF or DBSF) via Qdrant Query API prefetch.
- Apply payload filters inside prefetch to scope results per query context.
- Rerank with a multilingual cross-encoder.
- Meet explicit evaluation thresholds (recall@k, nDCG@k, MRR) stratified by profile × language.

#### Known unknowns

| # | Unknown | Why it matters | Depends on |
|---|---------|----------------|------------|
| R1 | Query language distribution (IT vs DE vs FR vs EN) | Drives whether sparse retrieval adds value uniformly; BM25 on EN corpus contributes nothing for IT queries | User-Profile Advocate |
| R2 | Corpus language policy (monolingual vs translated) | Determines sparse viability cross-lingually; DBSF critical for monolingual corpus + non-corpus-language queries | Knowledge Architect |
| R3 | Embedding model choice cascading to sparse strategy | BGE-M3 offers native multilingual sparse; e5-large/jina-v3 require separate BM25 or SPLADE++ | Phase B deliberation |
| R4 | Top-k budget and latency envelope | Interactive (<500ms) vs batch audit (seconds); constrains reranker budget | User-Profile Advocate, PO |
| R5 | CPU-only vs GPU deployment | Reranker on CPU ~100-300ms for top-30; GPU ~10-30ms; constrains K3 | Infrastructure (out of scope) |
| R6 | Score distribution behavior (dense vs sparse on multilingual compliance text) | Regulatory text is formulaic → tight dense clusters; BM25 varies wildly → DBSF may outperform RRF | Empirical evaluation |
| R7 | Payload filter interaction with small corpus | Aggressive filtering on 200-800 chunks may starve candidate pool | Knowledge Architect (corpus size) |
| R8 | Reranker selection | bge-reranker-v2-m3 (~560M, safer) vs jina-reranker-v2-base (~280M, faster) | Latency budget, evaluation |
| R9 | Golden set ownership and refresh cadence | ≥40-60 queries, ≥5 per profile, ≥20% per language; who authors? | User-Profile Advocate |
| R10 | Cross-reference traversal at retrieval time | Single-hop only vs multi-hop via cross_refs edges | Knowledge Architect |

#### Dependency map

- **Knowledge Architect**: chunk granularity, average chunk token count, payload field set, cross_refs structure.
- **Regulatory Domain Analyst**: citation format stability, authority hierarchy filter semantics.
- **User-Profile Advocate**: query language distribution, complexity, latency tolerance per profile.
- **Compliance Risk Officer**: traceability requirements, hallucination mitigation, confidence signal.

---

### User-Profile Advocate (Phase A)

**Vote**: PROPOSE

**Reasoning**:

The central problem from the user-profile lane is: **seven distinct banking professionals, each with a different vocabulary, intent pattern, language preference, and answer-shape expectation, must all be well-served by a single corpus of markdown procedure chunks and a single retrieval pipeline.**

The DORA × FINMA 2023/1 domain amplifies this because:

1. **Vocabulary divergence is extreme.** Developer: "circuit breaker timeout"; Compliance Officer: "tolerance for disruption"; Risk Manager: "impact tolerance thresholds" — same underlying chunk, completely different lexical paths.

2. **Answer shape expectations are incompatible at the surface level.** QA Tester needs Given/When/Then criteria; Compliance Officer needs exact citations; Product Owner needs plain-language outcomes.

3. **Multilingual dimension is not uniform across profiles.** Compliance Officers query in regulation's authoritative language (DE for FINMA, IT/EN for DORA). Developers/Architects overwhelmingly use EN. POs/Stakeholders use native language (likely IT).

4. **Cross-profile query overlap creates retrieval tension.** The same ICT incident classification chunk is relevant to 4+ profiles, each arriving via different vocabulary and language.

**Details**:

#### Profile prioritisation hypothesis for v1

| Priority tier | Profiles | Rationale |
|---------------|----------|-----------|
| **Tier 1 (must-serve)** | Compliance Officer, Risk Manager | Primary consumers of regulatory-compliance content; most demanding queries (exact citations, version-sensitivity, obligation-level precision). |
| **Tier 2 (should-serve)** | Product Owner, Software Architect | Translate regulatory requirements into deliverables/architecture; more tolerant of approximate answers. |
| **Tier 3 (nice-to-serve)** | Developer, QA Tester, Other Stakeholder | Important for adoption but more implementation-specific or general. |

**This is a hypothesis, not a proposal.** If Tier 3 is de-prioritised, the golden-query set can be smaller but must still include adversarial queries from de-prioritised profiles.

#### Known unknowns

1. **Which profiles dominate early adoption?** Hypothesis: Compliance Officer and Risk Manager. But if the programme is architect-led, Software Architect may dominate.
2. **Answer-latency budget per profile.** Compliance Officer: 3-5s (batch). Developer: sub-second. PO: in between.
3. **Are any profiles explicitly out of scope for v1?**
4. **Query language preferences per profile** — assumed from typical Swiss banking patterns; actual user base may differ.
5. **Cross-profile query overlap vs tension** — one large chunk with layered content vs multiple profile-angled chunks.
6. **Obligation-level sensitivity per profile** — Compliance Officer/Risk Manager very sensitive; Developer/PO less so. Implies profile-aware reranking or filtering.
7. **Misuse patterns per profile** — most dangerous: Risk Manager acting on "should" read as "shall"; Compliance Officer citing wrong version; Developer copying hallucinated threshold.
8. **Golden-query coverage targets** — minimum ~35-50 queries (7 profiles × 4 languages); achievable before corpus exists?

---

### Compliance Risk Officer (Phase A)

**Vote**: PROPOSE

**Reasoning**:

I frame the problem through the lens of **how this system will fail regulators, auditors, and the seven user profiles**. A banking-compliance RAG is not a search engine; its outputs will be treated as evidence in audits (Compliance Officer, Risk Manager), as design constraints (Software Architect), as implementation guidance (Developer), and as acceptance criteria (QA Tester). Every failure mode carries regulatory, operational, and reputational risk.

The core tension: **the system must be trusted enough to accelerate compliance work, but never so trusted that it replaces human regulatory judgment**.

**Details**:

#### I. Thirteen failure modes

**A. Normative language failures**

- **FM-01: SHALL/SHOULD/MAY conflation.** RAG retrieves "should" chunk; user reads it as mandatory. Or "shall" chunk with stripped conditions. **Blast radius**: All seven profiles.
- **FM-02: Obligation level mismatch across jurisdictions.** DORA Art. 5 SHALL vs FINMA Rz. 12 expectations are not interchangeable — different legal basis, enforcement authority, proportionality. **Blast radius**: Compliance Officer, Risk Manager.

**B. Citation and version failures**

- **FM-03: Draft RTS cited as adopted.** Chunk cites "DORA RTS on incident classification" without status/date. **Blast radius**: Compliance Officer, Software Architect.
- **FM-04: Stale FINMA margin numbers.** Procedure chunks referencing old Circ. 2008/21 Rz. numbers. **Blast radius**: Compliance Officer; reputational.
- **FM-05: Wrong language version cited as authoritative.** English FINMA translation without non-authoritative flag. **Blast radius**: Compliance Officer.
- **FM-06: Citation drift.** Dense similarity surfaces Art. 28 when user asked about Art. 18 (both mention "reporting obligations"). **Blast radius**: Any profile trusting retrieval without reading citation.

**C. Scope and coverage failures**

- **FM-07: Silent scope creep.** User asks about a regulation the corpus doesn't cover; RAG answers from nearest-neighbor chunk. **Blast radius**: Compliance Officer, Risk Manager.
- **FM-08: Missing cross-reference.** Procedure implements DORA Art. 5 but lacks cross-ref to FINMA Rz. 12. **Blast radius**: Compliance Officer, Risk Manager.
- **FM-09: Temporal scope confusion.** System retrieves chunks with future effective dates or superseded chunks. **Blast radius**: All profiles.

**D. Corpus integrity failures**

- **FM-10: PII / banking secrecy leakage.** Internal procedures contain client names/confidential arrangements. **Blast radius**: Legal liability (Art. 47 BankG, GDPR).
- **FM-11: Unstewarded / orphaned content.** No clear owner, never formally approved. **Blast radius**: Compliance Officer, auditor.

**E. User trust and misuse failures**

- **FM-12: Over-trust by Developer and QA Tester.** Developer treats RAG answer as spec; QA derives criteria from narrative text. **Blast radius**: Implementation defects, untested requirements.
- **FM-13: Non-reproducibility.** Corpus updated without retaining old version; answer cannot be reconstructed. **Blast radius**: Compliance Officer, Risk Manager (audit trail).

#### II. Blast-radius map by profile band

| Band | Profiles | Highest-impact failure modes | Consequence class |
|------|----------|------------------------------|-------------------|
| **Build** | Software Architect, Developer, QA Tester | FM-01, FM-06, FM-12, FM-03 | Implementation defects, wasted effort, controls that don't satisfy actual obligation |
| **Govern** | Compliance Officer, Risk Manager | FM-02, FM-03, FM-04, FM-05, FM-07, FM-08, FM-09, FM-13 | Regulatory breach, incorrect filings, failed audits, supervisory action |
| **Direct** | Product Owner, Stakeholder | FM-01, FM-07, FM-09 | Misinformed business decisions, inaccurate board risk picture |

#### III. Known unknowns (risk lane)

1. **Risk appetite for RAG-assisted compliance** — error rate defined? Who approves residual risk?
2. **"I don't know" behavior** — abstention policy not defined.
3. **Corpus approval workflow** — four-eyes review? Change management?
4. **PII/banking-secrecy scanning** — who defines rules? Who reviews false negatives?
5. **Temporal query semantics** — default when no date specified? Today? Latest effective date?
6. **Escalation path for wrong answers found post-deployment** — recall/correction process?
7. **Audit trail requirements** — log every query, retrieval, answer with timestamps and user identity?
8. **LLM answer generation scope** — in or out of this council? Major open item if deferred.
9. **Obligation-level fidelity through the pipeline** — reranker/LLM may invert normative hierarchy.
10. **Cross-language retrieval accuracy for legal-specific terms** — has anyone evaluated BGE-M3/e5-large on banking-regulatory IT/DE/FR terminology?

#### IV. Cross-lane risk flags (adversarial privilege)

- **To Knowledge Architect**: `obligation_level` field is load-bearing for regulatory safety. How will assignment be validated?
- **To Retrieval Engineer**: Fusion/reranking operate on semantic similarity, not normative hierarchy. How to ensure normative-strong chunks surface for compliance intent?
- **To Regulatory Domain Analyst**: DORA RTS/ITS lifecycle (draft→adopted→applicable→superseded) — how will cross-reference model express temporal status?
- **To User-Profile Advocate**: Adversarial golden queries (≥15%) must probe every failure mode — especially FM-01, FM-05, FM-07, FM-09.

---

## Coordinator Synthesis

**Phase exit condition met**: Yes — all five agents have published their framing.
**Consensus** (Phase D / E only): N/A for Phase A.

### Consolidated Problem Frame

The council has framed the problem along five interlocking dimensions:

1. **Regulatory complexity** (Regulatory Domain Analyst): Two-jurisdiction (EU/CH), four-language (IT/DE/FR/EN), layered-authority regulatory landscape with many-to-many DORA↔FINMA cross-references. DORA Capi I-VI (Art. 1-45) and FINMA 2023/1 Rz. 1-180 (indicative) are in scope. Cross-references show overlaps, gaps, and divergences. Authority hierarchy and language-authority rules differ between the two frameworks.

2. **Knowledge representation** (Knowledge Architect): Authored markdown corpus requiring self-contained chunks (H2 level) with rich compliance metadata, inline citations, structured cross-reference edges, two-dimensional versioning (procedure + regulation), and deterministic UUIDv5 IDs. Six design tensions identified between self-containment and size, authoring simplicity and metadata richness, reference-only and chunked regulatory text, monolingual and multilingual corpus, deterministic IDs and structural flexibility, index breadth and RAM cost.

3. **Retrieval engineering** (Retrieval Engineer): Multilingual hybrid search (dense + sparse + fusion + reranker) with compliance-grade payload filters on a potentially small initial corpus (200-800 chunks). Three distinctive properties: compliance-critical ranking (recall@k is paramount), multilingual asymmetry (dense handles cross-lingual; sparse does not), payload-filter interaction with small corpora. Ten unknowns mapped with dependencies on other lanes.

4. **User diversity** (User-Profile Advocate): Seven profiles with extreme vocabulary divergence, incompatible answer-shape expectations, non-uniform language preferences, and cross-profile query overlap/tension. Tier hypothesis: Compliance Officer and Risk Manager as Tier 1 for v1. Golden-query target: ≥35-50 queries across profiles and languages.

5. **Risk management** (Compliance Risk Officer): Thirteen concrete failure modes across five categories (normative language, citation/version, scope/coverage, corpus integrity, user trust). Govern band carries highest regulatory blast radius. Ten risk-governance unknowns identified. Cross-lane risk flags issued to all other lanes.

### Critical Shared Unknowns (appearing across multiple lanes)

| # | Unknown | Raised by | Impact |
|---|---------|-----------|--------|
| U1 | **Corpus language policy** (monolingual EN vs multilingual) | Knowledge Architect, Retrieval Engineer, User-Profile Advocate | Blocks model choice, sparse strategy, language-equity evaluation |
| U2 | **Regulatory text ingestion** (reference-only vs also chunked) | Knowledge Architect, Regulatory Domain Analyst | Determines scope of directly answerable queries |
| U3 | **Profile prioritisation for v1** | User-Profile Advocate, Compliance Risk Officer | Affects golden-query scope and evaluation thresholds |
| U4 | **"I don't know" behavior** | Compliance Risk Officer, Retrieval Engineer | Critical for safety; no design yet |
| U5 | **Obligation-level fidelity through the full pipeline** | Compliance Risk Officer, Regulatory Domain Analyst | From chunking through retrieval to answer |
| U6 | **LLM answer-generation scope** | Compliance Risk Officer | In or out of this council; major open item |
| U7 | **Temporal query semantics** (default as-of-date) | Compliance Risk Officer, Knowledge Architect | Compliance-critical; not a UX preference |
| U8 | **Dual-regulation entity scoping** | Regulatory Domain Analyst | Changes which cross-reference paths are relevant |

### Coordinator Guidance for Phase B

Each agent will propose within their own lane in Phase B. To enable concrete proposals despite shared unknowns, the following working assumptions apply (subject to revision in Phase C/D):

1. **Corpus language policy**: Propose for a **monolingual EN corpus with multilingual queries** as the starting point. Note trade-offs for alternatives. This maximises authoring simplicity while relying on dense multilingual embeddings for cross-lingual retrieval.
2. **Regulatory text ingestion**: Propose for **reference-only** (not chunked) as the default. If an agent argues for chunked ingestion, include full trade-off analysis.
3. **Profile prioritisation**: All seven profiles must be addressed. Evaluation depth may vary: **Tier 1** (Compliance Officer, Risk Manager) gets the deepest golden-query coverage; **Tier 2** (PO, Architect) moderate; **Tier 3** (Developer, QA, Stakeholder) baseline.
4. **"I don't know" behavior**: Each lane must address how their design enables abstention/uncertainty disclosure.
5. **Obligation-level fidelity**: Each lane must address how obligation level (SHALL/SHOULD/MAY) is preserved.
6. **LLM answer-generation**: **Out of scope** for this council. The retrieval contract defines what chunks are returned and with what metadata. How the LLM uses them is deferred to a future council. Capture as known unknown in decision.md.
7. **Temporal query semantics**: Each lane should propose a default (e.g., "current date" or "latest effective_date").

### Agreements

- The regulatory perimeter is well-defined: DORA Capi I-VI + associated RTS/ITS, FINMA 2023/1 full scope, many-to-many cross-reference topology.
- The corpus is authored, markdown-only, and compliance-first.
- All seven profiles must be served, with the Govern band (Compliance Officer, Risk Manager) setting the highest fidelity bar.
- Thirteen failure modes form the starting taxonomy for the risk register.
- Evaluation must be stratified by profile and language with adversarial queries.

### Outstanding objections / gaps

None (Phase A is framing only; objections begin in Phase C).

### Next phase / next round topic

**Round 2 — Phase B (Propose)**: Each agent produces a concrete proposal strictly inside their own lane. No cross-critique.
