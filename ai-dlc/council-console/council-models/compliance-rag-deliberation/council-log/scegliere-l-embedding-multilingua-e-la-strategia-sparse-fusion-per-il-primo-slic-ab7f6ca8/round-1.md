# Round 1 — Phase A — Scegliere l'embedding multilingua e la strategia sparse + fusion per il primo slice DORA × FINMA 2023/1

## Phase Announcement

Round 1 — Phase A (Frame)
Scope: Each agent reformulates the problem from their lane and lists known unknowns. No proposals, no cross-critique, no consensus check.
Votes allowed: PROPOSE (framing only), ABSTAIN, REJECT
Exit condition: Every agent has published their framing; Coordinator publishes a consolidated problem frame.

## Responses

### Regulatory Domain Analyst (Phase A)

**Vote**: PROPOSE

**Reasoning**:

The topic asks us to choose the multilingual embedding model, sparse strategy, and fusion method for the first vertical slice of the DORA × FINMA 2023/1 operational resilience RAG. From the regulatory domain perspective, this is not a purely technical decision — the choice of embedding and sparse/fusion pipeline directly determines whether the RAG can satisfy the **traceability, cross-reference integrity, versioning, and jurisdictional clarity** requirements that both regulations impose.

The regulatory surface that this first vertical slice must cover is substantial:

1. **DORA (Regolamento UE 2022/2554)** — All eight Capi are in scope at the reference level, but the operational resilience slice concentrates on:
   - **Capo II (Art. 5–16)**: ICT risk management framework, including the RTS on ICT risk management framework (Art. 15–16).
   - **Capo III (Art. 17–23)**: ICT-related incident management, classification, and reporting, including the RTS/ITS on incident classification (Art. 18, 20). This is where **normative verb precision** (SHALL vs SHOULD) matters most — DORA Art. 17 imposes strict obligations ("shall implement"), while certain provisions are discretionary ("may decide").
   - **Capo IV (Art. 24–27)**: Digital operational resilience testing, including TLPT.
   - **Capo V (Art. 28–44)**: ICT third-party risk management, including the register of information (Art. 28(3)) and the critical ICT third-party provider oversight framework.
   - **Capo VI (Art. 45)**: Information-sharing arrangements.

2. **FINMA Circular 2023/1** — The entire circular is in scope, with particular density in the thematic blocks for: ICT risk management (IKT-Risikomanagement), Cyber risk management (Cyberrisiko), Management of operational resilience (Management der operationellen Widerstandsfähigkeit), BCM, and Outsourcing (Auslagerung). Each block is addressed by margin numbers (Randziffern, Rz.), and the authoritative language is **German**.

3. **Cross-reference topology**: The DORA pillars and FINMA 2023/1 blocks overlap but diverge in important ways. The embedding/sparse/fusion pipeline must reliably retrieve both the DORA chunk and the corresponding FINMA chunk when a user asks a question that spans both jurisdictions — but must also keep them **separate** so answers do not collapse "EU directly applicable regulation" with "Swiss circular expectation."

**Details**:

**A. Language asymmetry is structurally unavoidable.**
- DORA is equally authentic in all 24 EU languages. For this project, IT/DE/FR/EN are the working set. A Compliance Officer in Zurich may query in DE and expect DORA chunks in IT or EN; a Product Owner in Milan may query in IT and expect a chunk whose canonical citation is `DORA Art. 8(3)(b)` rendered from the Italian Gazzetta Ufficiale.
- FINMA 2023/1 is authoritative **only in DE**. FR/IT/EN translations exist but are non-authoritative. The RAG must surface this distinction. An embedding model that performs asymmetrically across DE and IT could systematically suppress FINMA chunks when queried in IT, creating a compliance blind spot.

**B. Vocabulary mismatch across regulations is a retrieval hazard.**
- "Operational resilience" (EN) vs "operationelle Widerstandsfähigkeit" (DE, FINMA) vs "resilienza operativa digitale" (IT, DORA) are related but not identical concepts. DORA scopes "digital operational resilience"; FINMA scopes broader "operational resilience." A sparse retrieval method that relies on exact token matching will miss this; a dense embedding that collapses them will lose the distinction.
- Normative verbs drift across languages: "shall" / "deve" / "muss" / "doit" all carry strict obligation, but "should" / "dovrebbe" / "sollte" / "devrait" carry recommendation. The embedding model's ability to represent these nuances without collapsing them is a regulatory concern.

**C. Citation granularity drives retrieval requirements.**
- DORA citations go to article + paragraph + letter level: `DORA Art. 8(3)(b)`.
- FINMA citations go to margin number + optional sub-number: `FINMA 2023/1 Rz. 42.1`.
- A query like "DORA Art. 28(3)" must retrieve chunks containing that exact citation, not just semantically similar content about third-party risk. This is a **keyword precision** task where sparse retrieval adds value that dense embeddings alone cannot guarantee.

**D. Jurisdictional filtering is non-negotiable for compliance correctness.**
- The fusion strategy must not systematically favor one jurisdiction over the other — e.g., if BM25 scores on DE-language FINMA chunks are consistently higher than cosine similarity on IT-language DORA chunks, RRF vs DBSF will produce different jurisdictional balances.

**E. Effective-date versioning introduces temporal retrieval concerns.**
- DORA applied from 17 January 2025. FINMA 2023/1 from 1 January 2024, with transition provisions. RTS/ITS have their own adoption and application dates. The sparse component and payload filter on `effective_date` are the mechanisms that prevent returning outdated or not-yet-applicable provisions.

**Known unknowns:**

1. **RTS/ITS corpus inclusion scope**: Which RTS/ITS are in scope for the first slice? If we include draft RTS, the retrieval pipeline must distinguish `authority_level: "adopted_rts"` from `authority_level: "draft_rts"`.
2. **Monolingual corpus vs. multilingual corpus**: If monolingual, the embedding model's cross-lingual retrieval capability is critical. If translated, exact-match sparse becomes more effective but translation fidelity introduces compliance risk.
3. **Regulatory text ingestion policy**: Some profiles (Compliance Officer, Risk Manager) need exact regulatory wording. If we later ingest regulatory text fragments alongside procedures, the pipeline must handle both chunk types.
4. **Cross-reference density**: High cross-reference density in chunks could produce false sparse matches.
5. **Query language distribution**: Per-language performance asymmetry of embedding models matters differently depending on actual distribution.
6. **Normative verb preservation under embedding**: Can any candidate reliably distinguish "shall" from "should" in the embedding space?
7. **FINMA 2023/1 interaction with FINMA Circ. 2018/3 (Outsourcing)**: Is 2018/3 in scope for the first slice?

---

### Knowledge Architect (Phase A)

**Vote**: PROPOSE

**Reasoning**:

The topic asks us to choose the embedding model, sparse strategy, and fusion approach for the first DORA × FINMA 2023/1 slice. From the knowledge-representation lane, these choices are deeply coupled to corpus structure, payload design, and chunk geometry. The embedding model determines the semantic space in which chunks live; the sparse strategy determines whether lexical features (regulatory citation tokens like "Art. 5", "Rz. 12", obligation verbs like "SHALL"/"MUSS") are captured faithfully; the fusion strategy determines how these two signals combine before the reranker sees candidates.

**Details**:

### 1. The core tension: chunk as retrieval unit vs. chunk as compliance unit

A compliance chunk is not a generic text fragment. Each chunk corresponds to one H2 section of a procedure file, carrying mandatory footer metadata (`RegulationRefs`, `ObligationLevel`, `AuthorityLevel`, `EffectiveDate`, `Audience`, `Language`). This means:

- **Chunk length is variable.** An H2 section covering a single SHALL obligation with two citation lines might be 80 tokens. A complex operational resilience procedure section with subsections (H3 folded into the parent H2) might reach 600–800 tokens. Embedding models have different sweet spots: BGE-M3 and jina-embeddings-v3 handle up to 8192 tokens, multilingual-e5-large up to 512 tokens natively. The model choice therefore feeds back into whether we need a chunking discipline that enforces a maximum token budget per H2, or whether we accept variable-length chunks.

- **Citation tokens are high-value sparse signals.** Strings like "DORA Art. 5", "FINMA 2023/1 Rz. 12", "Art. 6(1)(a)" are quasi-identifiers. A Compliance Officer querying "DORA Art. 11 incident reporting" expects exact lexical matching on "Art. 11" to boost recall. The sparse strategy interacts with the corpus: if BM25 uses a standard tokenizer, "Art." might be a stop word or "Rz." might be split unhelpfully. BGE-M3 native sparse uses the same learned tokenizer as its dense component, which may handle these tokens more coherently — or may not.

- **The `language` field creates a retrieval asymmetry.** If our internal procedures are authored in one language (e.g., EN or IT), a Compliance Officer querying in DE expects cross-lingual dense retrieval to find the chunk. But the sparse channel — especially BM25 — will fail on cross-lingual queries. If BGE-M3 native sparse has any cross-lingual capacity (shared multilingual tokenizer), that is an argument in its favor.

### 2. Payload-level implications of the embedding/sparse choice

- If sparse retrieval is weak on cross-lingual queries, we may need `language` as a soft filter, allowing the dense channel to retrieve cross-lingual chunks while sparse focuses on same-language matches. Fusion must handle asymmetric candidate sets.
- The `article_or_margin` keyword index enables structured filtering independent of embedding/sparse. This payload filter acts as a precision lever that partially compensates for sparse-channel weaknesses on citation tokens. The question: do we rely on this payload filter as primary for citation matching, or expect sparse to handle it?

### 3. Cross-reference traversal and the embedding model

The `cross_refs` payload field enables structured edges between chunks. If we move to multi-hop retrieval, the embedding model must produce vectors that are semantically close for related chunks even when surface text differs. BGE-M3's multi-vector mode (ColBERT-style) could support finer-grained token-level matching, but this is speculative.

### 4. Known unknowns

1. **Chunk size distribution**: We do not know the actual token-length distribution of H2 chunks because the procedure corpus does not exist yet. If the distribution has a long tail exceeding 512 tokens, multilingual-e5-large's 512-token limit becomes a hard constraint.
2. **Regulatory citation tokenization**: How do the three candidates tokenize identifiers like "Art. 5(1)(a)" or "Rz. 12.1"? If any candidate destructively splits these, it impairs both dense and sparse.
3. **Cross-lingual sparse recall**: For a monolingual corpus queried in other languages, what is the recall delta between BM25 (near zero cross-lingual) and BGE-M3 native sparse (potentially some cross-lingual via shared subword vocabulary)?
4. **Language policy decision upstream**: The embedding/sparse/fusion choice depends on whether the corpus is monolingual-authored or multilingual. If multilingual (translated companions), sparse operates in same-language mode and the cross-lingual problem disappears — but corpus size multiplies.
5. **Canonical procedure template**: Is the template a deliberation output or a given? Chunk granularity could shift from H2 to paragraph or hybrid.
6. **Obligation-level semantics in embeddings**: Do we expect the dense channel to learn SHALL vs SHOULD, or treat this as purely a metadata filter?
7. **Fusion tuning per profile**: Different profiles may benefit from different dense/sparse weights. Does fusion need to be profile-aware?

---

### Retrieval Engineer (Phase A)

**Vote**: PROPOSE

**Reasoning**:

Il problema che questo council deve risolvere dal punto di vista della retrieval engineering si articola in tre decisioni interdipendenti — embedding denso, strategia sparse, e fusione — sotto vincoli non negoziabili di multilingualità, ibridità e tracciabilità compliance-grade. La pipeline di retrieval deve servire sette profili bancari che interrogano in almeno quattro lingue (IT, DE, FR, EN) un corpus di procedure interne in markdown che referenzia DORA e FINMA 2023/1 tramite citazioni stabili.

Le tre decisioni (sezioni 2.1, 2.2, 2.3 del design memo) non sono indipendenti:
- Se si sceglie **BGE-M3** come embedding, si ha nativamente dense + sparse dallo stesso modello, con tokenizzazione coerente. Questo riduce la complessità operativa ma vincola la strategia sparse.
- Se si sceglie **multilingual-e5-large** (o la variante base come nel progetto di riferimento RAG-EPD), serve un sistema sparse separato (BM25 o SPLADE++), con costi operativi aggiuntivi.
- Se si sceglie **jina-embeddings-v3**, si ottiene flessibilità Matryoshka e task-aware LoRA, ma con preoccupazioni di licenza commerciale e complessità di gestione adapter.
- La scelta della fusione (RRF vs DBSF) dipende da quanto le distribuzioni di score divergono tra dense e sparse, il che dipende dalle lingue in gioco e dal tipo di sparse scelto.

**Details**:

### Inquadramento del problema di retrieval

1. **Ricerca ibrida multilingue su corpus di procedure compliance**: la qualità di retrieval ha implicazioni regolamentari. Un chunk mancato (recall fallito) può significare una risposta che omette un obbligo SHALL. Un chunk errato al primo posto (MRR basso) può significare una citazione alla versione sbagliata di un RTS.

2. **Cross-lingual retrieval è imprescindibile**: il Compliance Officer potrebbe interrogare in tedesco su una procedura scritta in italiano che referenzia DORA e FINMA 2023/1 (autoritativo in DE). Il modello di embedding DEVE gestire query-lingua ≠ chunk-lingua senza degrado significativo.

3. **Sparse retrieval per terminologia tecnica e identificatori regolamentari**: termini come "Rz. 45", "Art. 11(2) DORA", "TLPT", "ICT third-party" sono keyword-like e beneficiano della componente sparse. La scelta del tokenizer è critica.

4. **Qdrant come piattaforma nativa**: supporta named vectors (dense + sparse sullo stesso punto), prefetch + fusion server-side (RRF e DBSF nativi), e payload indexes per filtraggio.

5. **Budget di latenza**: 150–450 ms totali su CPU per embed + query + rerank. Per uso interattivo servono risposte sub-secondo.

### Incognite note (decision-blocking unknowns)

| # | Incognita | Perché blocca | Chi può risolverla |
|---|-----------|---------------|---------------------|
| **U1** | **Distribuzione linguistica delle query** | La scelta tra embedding models ha performance asimmetriche per lingua. Senza la distribuzione attesa, non possiamo ottimizzare. | User-Profile Advocate, Regulatory Domain Analyst |
| **U2** | **Politica linguistica del corpus** | Se il corpus è monolingue IT ma le query arrivano in DE/EN, il carico sul cross-lingual retrieval è massimo. | Knowledge Architect |
| **U3** | **Vincolo .NET 9 + ONNX dal progetto RAG-EPD** | Il progetto di riferimento usa `multilingual-e5-base` (768 dim) come ONNX in-process. Se banking-rag segue lo stesso pattern, questo potrebbe escludere BGE-M3 native sparse e favorire la famiglia e5. | Coordinator / Software Architect |
| **U4** | **Disponibilità GPU vs CPU-only** | Tutti e tre i candidati (~560M params) e entrambi i reranker sono eseguibili su CPU, ma con latenze diverse. Impatta il top-N budget per la fusione. | Coordinator / stakeholder infrastrutturale |
| **U5** | **Dimensione attesa del corpus** | Impatta sparse (SPLADE++ ha costi di ingestion proporzionali) e necessità di quantizzazione. Con < 10.000 chunk, la quantizzazione non serve. | Knowledge Architect |
| **U6** | **Granularità del chunk** | Chunk troppo grandi diluiscono il segnale embedding; troppo piccoli perdono contesto per il reranker. | Knowledge Architect |
| **U7** | **Metriche e soglie di deployment** | Senza soglie concrete (recall@20, nDCG@10, MRR) per profilo × lingua, non c'è criterio per dichiarare la pipeline sufficiente. | User-Profile Advocate, Compliance Risk Officer |
| **U8** | **Interazione tra filtraggio payload e fusione** | Se i filtri sono troppo restrittivi, il pool per la fusione si riduce. Se troppo permissivi, il reranker lavora più duramente. | Knowledge Architect, User-Profile Advocate |

### Spazio decisionale (senza proposte specifiche)

1. **Embedding denso** (2.1): uno tra BGE-M3, multilingual-e5-large, jina-embeddings-v3 — motivato da copertura linguistica, compatibilità ONNX/.NET, footprint, benchmark (MIRACL, MTEB).
2. **Strategia sparse** (2.2): BM25 (via FastEmbed o analyzer custom), SPLADE++, o BGE-M3 native sparse — motivato da matching terminologia regolamentare, copertura multilingue, compatibilità con l'embedding scelto.
3. **Fusione** (2.3): RRF o DBSF — motivato da asimmetria delle distribuzioni di score, semplicità vs ottimalità, supporto Qdrant nativo.

---

### User-Profile Advocate (Phase A)

**Vote**: PROPOSE

**Reasoning**:

The topic — choosing the multilingual embedding model, sparse strategy, and fusion approach — is not a pure infrastructure decision. It is a **retrieval-quality decision**, and retrieval quality is experienced differently by each of the seven profiles. The choice of embedding, sparse, and fusion directly determines whether **cross-profile, cross-lingual retrieval** works or produces silent failures.

My framing: **"Which embedding/sparse/fusion stack ensures that all seven profiles, querying in their natural language and vocabulary, retrieve the correct procedure chunks at acceptable quality?"**

**Details**:

### 1. Who asks what, in which language, with which expectation

**Axis 1 — Query vocabulary distance from corpus vocabulary**

| Profile | Vocabulary overlap with corpus | Implication for retrieval |
|---------|-------------------------------|--------------------------|
| Compliance Officer | Very high — exact regulatory terms | Sparse alone might suffice for many queries; dense must not dilute exact-match signals |
| Risk Manager | High — risk-framework terms | Hybrid benefits: sparse catches acronyms, dense catches semantic equivalents |
| Software Architect | Medium — mixes regulatory + architectural | Dense must bridge regulatory to architectural vocabulary |
| Developer | Low-to-medium — implementation jargon | Dense must bridge implementation to procedure-level descriptions |
| QA Tester | Medium — testing jargon mapped to procedure criteria | Dense must bridge testing to procedure chunks |
| Product Owner | Low — business/delivery language | Almost entirely dependent on dense semantic matching |
| Other stakeholder | Variable — plain language | Dense must handle paraphrastic distance |

**Key insight**: Compliance Officer and Risk Manager benefit most from sparse (exact lexical match). Developer and Product Owner benefit most from dense (semantic bridging). **The fusion strategy is the mechanism that prevents profile-biased retrieval.** Over-weighting sparse serves Govern band; over-weighting dense may blur the exact-match precision Compliance Officers need.

**Axis 2 — Query language distribution**

| Profile | Expected dominant language(s) |
|---------|-------------------------------|
| Compliance Officer | DE (FINMA), IT (DORA IT text), EN |
| Risk Manager | EN, DE (FINMA), IT (internal) |
| Software Architect | EN dominant |
| Developer | EN overwhelming majority |
| QA Tester | EN (test frameworks), IT (internal procedures) |
| Product Owner | IT (Swiss-Italian bank), EN (international) |
| Other stakeholder | IT, DE, FR (native language) |

**Key insight**: If procedures are authored in a single language, **cross-lingual retrieval is the default mode** for many profiles. The embedding model's multilingual alignment quality is a first-order concern.

### 2. Cross-profile tensions

1. **Precision vs. recall across bands.** Govern needs high precision (right article, right version). Build needs broader recall (conceptually related sections). Direct needs recall with readability. A single fusion weight cannot optimise for all three.
2. **Sparse retrieval's language barrier.** BM25 is inherently monolingual. Cross-lingual queries get nothing from BM25 unless the chunk contains the query language term.
3. **Normative verb sensitivity.** Dense embeddings may map "shall" and "should" to similar vectors. A Risk Manager asking about mandatory reporting may get advisory recommendations ranked equally.
4. **Acronym and identifier handling.** Dense embeddings handle "DORA Art. 28(3)" poorly. Sparse is essential for identifier-based queries.

### 3. Known unknowns

1. **Which profiles dominate in the first vertical slice?** If Govern band is the primary audience, tune for precision. If Build band is equal, requirements change.
2. **Acceptable answer-latency budget per profile.** Compliance Officer may tolerate 3–5s. Developer needs sub-second.
3. **Corpus authoring language.** If Italian only, cross-lingual retrieval is mandatory for DE/EN/FR queries.
4. **Query language distribution in practice.** No empirical data exists yet.
5. **Profile-specific retrieval filters vs. universal retrieval.** Will there be profile-aware query routing or a single fusion configuration?
6. **Evaluation baseline.** We have no golden set and the corpus does not exist yet.
7. **"False friends" impact on dense embeddings.** Cross-lingual pitfalls like "controllo" (IT) vs "control" (EN).

---

### Compliance Risk Officer (Phase A)

**Vote**: PROPOSE

**Reasoning**:

From a risk perspective, this is not a standard information-retrieval optimisation problem. Every retrieval failure in this system has a compliance consequence. The central risk thesis: **the embedding/sparse/fusion stack is the first gate between a user question and a regulatory answer. Any systematic bias in that gate — by language, by jurisdiction, by normative strength — propagates silently to every downstream consumer.** The reranker is a safety net, not a fix. If the candidate set is poisoned (wrong jurisdiction, wrong language version, stale RTS), reranking cannot recover what was never retrieved.

**Details**:

### Failure Mode 1: Language-asymmetric retrieval quality (high likelihood, high impact)

All three embedding candidates claim "100+ languages," but benchmark performance is not uniform. BGE-M3 and multilingual-e5-large are trained predominantly on English and Chinese; IT, DE, FR are secondary. If the dense embedding systematically ranks EN chunks higher than DE chunks for the same semantic content:

- A **Compliance Officer** querying in DE about FINMA 2023/1 may receive an EN translation ranked above the DE-authoritative chunk.
- A **Risk Manager** querying in IT about DORA incident-reporting may get a chunk with different normative phrasing.

**Blast radius**: Govern band. The failure is silent — the user sees a plausible answer from the wrong language version. Before a regulator, citing the EN translation of FINMA 2023/1 as authoritative is a finding.

### Failure Mode 2: Sparse strategy amplifies or suppresses regulatory terminology (medium likelihood, high impact)

- If BM25 tokenization is not language-aware (no per-language analyzer), German compounds will be treated as single tokens and will not match partial queries ("IKT-Risiko" vs "IKT-Risikomanagement").
- If BGE-M3 native sparse is used, dense and sparse share a tokenizer — failures are correlated across both retrieval paths, eliminating independence.

**Blast radius**: All profiles. Build band particularly vulnerable (implementation-level terms may not appear in regulatory text).

### Failure Mode 3: Fusion strategy masks jurisdiction confusion (medium likelihood, very high impact)

Dense returns DORA chunks (EU); sparse returns FINMA chunks (CH); fusion interleaves them without awareness. The user sees both as if equivalent.

**Blast radius**: Govern and Direct bands. DORA is directly applicable EU law; FINMA 2023/1 is a Swiss circular. They overlap but diverge on thresholds, requirements, and oversight. Treating them as interchangeable is a material finding.

### Failure Mode 4: Embedding model cannot distinguish normative force (medium likelihood, very high impact)

"The institution shall report major ICT incidents" and "The institution should consider reporting ICT incidents" are semantically close but normatively opposite. Dense retrieval ranks them similarly.

**Blast radius**: Govern band primarily, also Build band (Developer implementing reporting logic based on "should" instead of "shall").

### Failure Mode 5: Stale or draft regulatory content surfaced with equal confidence (medium likelihood, high impact)

The embedding/sparse/fusion stack has no mechanism to detect staleness. A chunk citing a draft RTS embeds and retrieves identically to the final adopted version.

**Blast radius**: Compliance Officer cites outdated RTS to regulator. Risk Manager bases thresholds on superseded draft. This failure is not solvable at embedding/fusion layer — requires `effective_date` versioning in payload.

### Failure Mode 6: Over-trust amplified by retrieval confidence (high likelihood, medium impact)

If DBSF normalises scores to 0–1, everything looks like a probability. Users may over-trust.

**Blast radius**: All profiles. Build band most exposed (misuse patterns lead to code and test artefacts hard to recall).

### Summary of known unknowns blocking risk acceptance

1. **No domain-specific multilingual benchmarks** for IT/DE/FR regulatory text on any candidate.
2. **BM25 tokenizer language awareness** in Qdrant/FastEmbed: does it support DE compound decomposition, IT morphological analysis?
3. **Risk owner**: who accepts residual risk that the embedding/fusion stack introduces language asymmetry, jurisdiction confusion, or normative-force conflation?
4. **Escalation path for low-confidence retrieval**: when fusion score is below threshold, does the system abstain, disclose uncertainty, or answer anyway?
5. **Correlation between dense and sparse failure modes** with BGE-M3: same tokenizer, same training biases — risk concentration.
6. **DBSF score normalisation can create false confidence**: normalised scores look like probabilities to consumers.

---

## Coordinator Synthesis

**Phase exit condition met**: Yes — all five agents have published their Phase A framing.
**Consensus** (Phase D / E only): N/A (Phase A does not check consensus)
**REJECT votes**: None

### Consolidated Problem Frame

The council must choose — with trade-off-driven justification — the multilingual dense embedding, sparse retrieval strategy, and fusion method for the first DORA × FINMA 2023/1 vertical slice. This is not a standard retrieval-engineering optimisation: it is a **compliance control point** where systematic bias (by language, jurisdiction, or normative strength) propagates silently to seven distinct banking profiles.

#### In-scope questions

1. Which multilingual dense embedding (BGE-M3, multilingual-e5-large, jina-embeddings-v3) best serves cross-lingual retrieval across IT/DE/FR/EN for banking-regulatory procedure text?
2. Which sparse strategy (BM25 via FastEmbed, SPLADE++, BGE-M3 native sparse) best handles regulatory identifiers (`Art. X`, `Rz. Y`), compliance terminology, and multi-language lexical matching?
3. Which fusion strategy (RRF, DBSF) balances profile-specific retrieval needs — precision for Govern band, recall for Build band, readability for Direct band — without masking jurisdictional or normative-force distinctions?

#### Out of scope

- Code, backlog, deployment artefacts (per topic constraint)
- Reranker choice (section 2.4 of the design memo — noted as coupling point only)
- Full corpus template and payload schema (sections 2.5–2.7 — referenced as coupling points)
- Qdrant collection layout details (section 2.6 — referenced as coupling point)

#### Shared unknowns across all lanes

| # | Unknown | Impact | Owner(s) |
|---|---------|--------|----------|
| S1 | **Corpus language policy** — monolingual vs multilingual | Blocks cross-lingual vs same-language assumption for all three decisions | Knowledge Architect (primary), Regulatory Domain Analyst |
| S2 | **Query language distribution across profiles** | Determines which per-language performance asymmetries matter | User-Profile Advocate (primary), Regulatory Domain Analyst |
| S3 | **Chunk size distribution** (corpus does not exist yet) | Determines whether multilingual-e5-large's 512-token limit is a hard blocker | Knowledge Architect |
| S4 | **.NET 9 + ONNX constraint from RAG-EPD reference** | May eliminate candidates (BGE-M3 sparse via ONNX not trivial) or favor the e5 family | Coordinator (to be resolved as assumption) |
| S5 | **GPU vs CPU-only deployment** | Affects latency budgets, top-k sizing, reranker feasibility | Coordinator (to be resolved as assumption) |
| S6 | **Risk owner** — who accepts residual risk | Without a named owner, every residual risk is unowned | Compliance Risk Officer (flagged; resolution is outside council scope) |
| S7 | **Evaluation baseline** — no golden set, no corpus yet | Evaluation plan must specify how to validate choices pre-corpus | Retrieval Engineer, User-Profile Advocate |

#### Failure modes identified in Phase A

| Code | Failure mode | Raised by | Blast radius |
|------|--------------|-----------|-------------|
| FM-01 | Language-asymmetric retrieval quality | Regulatory Domain Analyst, Compliance Risk Officer | Govern band (silent wrong-language answers) |
| FM-02 | Sparse strategy suppresses/amplifies regulatory terminology | Knowledge Architect, Compliance Risk Officer | All profiles (citation tokens, compound nouns) |
| FM-03 | Fusion masks jurisdictional confusion (EU vs CH) | Regulatory Domain Analyst, Compliance Risk Officer | Govern + Direct (interleaved DORA/FINMA without distinction) |
| FM-04 | Embedding cannot distinguish normative force (SHALL vs SHOULD) | Regulatory Domain Analyst, Compliance Risk Officer | Govern + Build (wrong obligation level in answers) |
| FM-05 | Stale/draft content surfaced with equal confidence | Compliance Risk Officer | Govern (outdated RTS cited) — not solvable at embedding layer |
| FM-06 | Over-trust amplified by retrieval confidence scores | Compliance Risk Officer, User-Profile Advocate | All profiles (DBSF normalised scores look like probabilities) |

#### Working assumptions for Phase B

To unblock Phase B proposals, the following working assumptions are adopted. Phase B proposals should state sensitivity to these assumptions and note where a different assumption would change their recommendation:

1. **Corpus language**: assume **monolingual procedures** (authored in the team's working language, likely IT or EN) with multilingual queries. This is the harder cross-lingual scenario and makes the choice more conservative.
2. **ONNX/.NET constraint**: acknowledge the RAG-EPD precedent (multilingual-e5-base via ONNX in .NET 9) as context but **do not treat it as a hard constraint** for this council's analytical scope. The design memo documents the trade-off; the implementation council resolves the binding.
3. **Deployment**: assume **CPU-only** for the first slice (conservative latency budgets).
4. **Corpus size**: assume **hundreds to low thousands** of chunks (small corpus, no quantization needed).
5. **Chunk granularity**: assume **H2-level chunks, 100–600 tokens** as a working range, pending corpus design deliberation.

### Agreements

All five agents agree on:
- The embedding/sparse/fusion choice is compliance-load-bearing, not merely a performance optimisation.
- Cross-lingual retrieval is mandatory (not optional) regardless of corpus language policy.
- Sparse retrieval is essential for regulatory identifier matching (`Art. X`, `Rz. Y`).
- Fusion strategy has profile-equity implications — it must not systematically favor one band over another.
- The reranker is a safety net, not a substitute for good candidate generation.
- Payload-level filters (`jurisdiction`, `language`, `effective_date`, `article_or_margin`) partially compensate for embedding/sparse weaknesses but do not eliminate the need for good retrieval quality.

### Outstanding unknowns

S1 (corpus language policy) and S2 (query language distribution) are the most decision-blocking unknowns. Phase B proposals should adopt the working assumptions above and note sensitivity.

### Next phase / next round topic

**Round 2 — Phase B (Propose)**: each agent produces a concrete proposal inside their own lane. No cross-critique.
