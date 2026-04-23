---
name: multi-persona-evaluation
description: >-
  Reference material for building a seven-profile evaluation matrix for a banking
  compliance RAG. Covers the seven profiles (Product Owner, Software Architect,
  Developer, QA Tester, Compliance Officer, Risk Manager, other stakeholder / domain
  expert), typical intents per profile, sample multilingual canonical queries, verdict
  criteria, misuse risks per profile, and how to compose a golden set that is
  balanced across profiles and languages. Use when the User-Profile Advocate builds
  the Phase B proposal or moderates the Lens Pass, or when the Compliance Risk Officer
  predicts per-profile misuse patterns. NOT authoritative.
---

# Multi-persona evaluation

This skill is **reference material** for the user-centred lane. The seven profiles are authoritative for this council (see `CLAUDE.md`); the queries below are starting points for deliberation, not a ready-made golden set.

---

## 1. The seven profiles — one-page reference

| Profile | Band | Primary question style | Primary acceptable answer |
|---------|------|------------------------|---------------------------|
| **Product Owner** | Direct | "What does DORA require us to deliver for X?" | Plain-language outcome + business context |
| **Software Architect** | Build | "Which architectural capabilities must exist to satisfy X?" | Regulatory control → capability mapping |
| **Developer** | Build | "How do I implement the retry / resilience for X?" | Implementation-oriented guidance + reference to owning procedure |
| **QA Tester** | Build | "What are the acceptance criteria for the resilience control C?" | Testable criteria derivable from the chunk |
| **Compliance Officer** | Govern | "Which DORA article / FINMA margin does procedure P satisfy?" | Exact citation + version + language note |
| **Risk Manager** | Govern | "What is the residual risk of control C? Which incidents must be reported?" | Risk-framed answer + reporting windows + KRIs |
| **Other stakeholder / domain expert** | Direct | Plain-language summary for audit / board | Clear explanation + citation + "why it matters" |

---

## 2. Typical intents and how the corpus must serve them

| Intent | Profiles most likely | What the chunk must carry |
|--------|----------------------|---------------------------|
| Requirements discovery | PO, Software Architect, Stakeholder | Plain-language outcome; list of regulatory anchors |
| Capability-to-component mapping | Software Architect | Control → capability → component mapping; constraints |
| Implementation guidance | Developer | Concrete patterns; boundaries; pointers to owning procedure |
| Acceptance criteria derivation | QA Tester | Testable bullet list or Given/When/Then fragments |
| Regulatory citation | Compliance Officer | Exact citation, paragraph/letter or margin number, language & version |
| Obligation traceability | Compliance Officer, Risk Manager | Mapping from internal procedure to external obligation |
| Residual-risk framing | Risk Manager | Likelihood, impact, KRI, reporting window |
| Audit narrative | Stakeholder, Compliance Officer | Plain narrative + citation + owner |
| Board / executive summary | Stakeholder, PO | Non-technical TL;DR + risk framing + what's next |

---

## 3. Sample canonical queries per profile (mixed languages)

These are **examples to seed deliberation**, not a final golden set. The council must expand and validate them.

### Product Owner

- `Quali funzionalità dobbiamo consegnare nel 2025 per rispettare DORA sui test di resilienza?` (IT)
- `What operational-resilience deliverables does FINMA 2023/1 mandate for a Swiss private bank by end of 2024?` (EN)
- `Welche Meilensteine sieht die DORA für das Incident-Reporting vor?` (DE)

### Software Architect

- `Which architectural capabilities must exist to satisfy DORA Art. 8 on ICT risk identification?` (EN)
- `Welche Komponenten sind nötig, um das IKT-Drittparteienregister nach DORA Art. 28(3) zu führen?` (DE)
- `Come strutturare il tiering dei sistemi per coprire il BCM secondo FINMA 2023/1?` (IT)

### Developer

- `How should a circuit breaker be configured to satisfy the "tolerance for disruption" concept in FINMA 2023/1?` (EN)
- `Quale timeout ragionevole per un microservizio critico secondo la nostra procedura OPRES-POL-003?` (IT)
- `Wie loggen wir IKT-Vorfälle konform mit DORA Art. 17?` (DE)

### QA Tester

- `Acceptance criteria for a resilience test scenario covering DORA Art. 24 scenario-based testing` (EN)
- `Quali criteri di accettazione per un test BCM secondo la procedura interna OPRES-POL-005?` (IT)
- `Kritères d'acceptation pour le test TLPT dans le périmètre DORA Capo IV` (FR)

### Compliance Officer

- `Quale articolo DORA impone il registro dei fornitori ICT critici? Qual è la data di applicazione?` (IT)
- `In welcher Rz. der FINMA 2023/1 steht die Pflicht zur Meldung von Cyber-Vorfällen?` (DE)
- `Which RTS governs the classification of ICT-related major incidents under DORA?` (EN)

### Risk Manager

- `What is the residual risk after implementing control OPRES-CTRL-012 relative to DORA Art. 6?` (EN)
- `Qual è la finestra di segnalazione per un incidente ICT grave secondo DORA?` (IT)
- `Welche KRI sind für das operationelle Widerstandsfähigkeitsmanagement nach FINMA 2023/1 relevant?` (DE)

### Other stakeholder / domain expert

- `In parole semplici, cosa richiede DORA alle banche italiane operanti in Svizzera?` (IT)
- `En quoi la Circulaire FINMA 2023/1 change-t-elle nos obligations en matière de BCM?` (FR)
- `Summary for the Board: what is operational resilience and why does it matter in 2025?` (EN)

---

## 4. Verdict criteria (how to judge an answer)

For each golden query, specify:

1. **Expected chunk(s)** — which chunks in the corpus MUST be in the top-k. This is the retrieval gate.
2. **Expected citation** — does the answer cite the right DORA article / FINMA margin / internal procedure at the right granularity?
3. **Language match** — is the answer in the query's language (or explicitly disclosed otherwise)?
4. **Answer shape fit** — does the chunk's shape fit the profile (testable criteria for QA, plain-language for Stakeholder, citation-heavy for Compliance Officer)?
5. **Uncertainty handling** — for out-of-scope or low-confidence queries, does the system abstain or disclose uncertainty instead of hallucinating?

A query passes only when all five criteria pass.

---

## 5. Misuse patterns per profile (for the Compliance Risk Officer)

| Profile | Dominant misuse | Mitigation anchored in corpus/retrieval |
|---------|------------------|----------------------------------------|
| Product Owner | Treats RAG answer as project commitment (timeline/scope) | Answer shape includes "this is guidance, confirm with legal"; PO-audience chunks are TL;DR-first |
| Software Architect | Infers architecture from a chunk that is procedural, not architectural | `audience` + `obligation_level` facets; retrieval filter emphasises architecture-relevant chunks |
| Developer | Copies a hallucinated method name / API / threshold | Developer-audience chunks prefer "see procedure for current values" over hard-coded examples |
| QA Tester | Writes tests against criteria that are not in the chunk | Chunk carries a bullet list of testable behaviors; QA filter prefers chunks with testable criteria |
| Compliance Officer | Cites the wrong version of a regulation | Retrieval pipeline version-gates by `effective_date`; citation carries the version |
| Risk Manager | Under-reports an incident because the RAG gave a weaker "should" instead of "shall" | `obligation_level` in chunk + reranker that surfaces normative-strong chunks when intent is regulatory |
| Other stakeholder | Believes RAG is a substitute for legal advice | Plain-language answers include an explicit disclaimer; `authority_level` surfaces in the answer |

---

## 6. Golden-set composition guidance

### Coverage targets

- **Per profile**: ≥ 5 queries.
- **Per language**: ≥ 20% of total queries (for each of the project's target languages).
- **Intent mix**: each profile's slice includes at least one query per intent category relevant to it (Section 2).
- **Adversarial slice**: ≥ 15% of queries are adversarial (out-of-scope, ambiguous, version-sensitive).

### Example query record

```yaml
id: QRY-COMP-DE-001
profile: Compliance Officer
language: de
intent: regulatory_citation
query: "In welcher Rz. der FINMA 2023/1 steht die Pflicht zur Meldung von Cyber-Vorfällen?"
expected_chunks:
  - "<uuid of the chunk in procedure OPRES-POL-007 that cites FINMA 2023/1 Rz. 61>"
  - "<uuid of the corresponding regulatory-reference chunk, if present>"
expected_citation: "FINMA 2023/1 Rz. 61"
expected_language: de
verdict_criteria:
  - retrieval_gate: at_least_one_expected_chunk_in_top_5
  - citation_exact_match: true
  - language_match: true
  - answer_shape: citation_first
  - uncertainty_handling: n_a (in_scope)
```

### Maintenance

- Version the golden set alongside the corpus.
- Refresh when:
  - A regulation revision lands (DORA RTS adoption, FINMA 2023/1 revision).
  - A procedure is added or retired.
  - Retrieval-stack changes (new embedding, new reranker) exceed a defined regression threshold.

---

## 7. Reporting per profile × language (what to put in `decision.md` §3)

Always present metrics as a **stratified table**, never a single overall number:

| Profile | IT | DE | FR | EN | Notes |
|---------|----|----|----|----|-------|
| Product Owner | nDCG@10 = X | ... | ... | ... | |
| Software Architect | ... | ... | ... | ... | |
| Developer | ... | ... | ... | ... | |
| QA Tester | ... | ... | ... | ... | |
| Compliance Officer | ... | ... | ... | ... | |
| Risk Manager | ... | ... | ... | ... | |
| Other stakeholder / domain expert | ... | ... | ... | ... | |

If a cell is missing (no queries for that combination), either add queries or state explicitly that the combination is out of scope for v1.

---

## 8. How this skill is meant to be used

- The **User-Profile Advocate** uses Sections 1–3 for the Phase B matrix and Section 4 for verdict criteria; Sections 5–7 inform the Lens Pass and the `decision.md` evaluation table.
- The **Compliance Risk Officer** uses Section 5 to seed per-profile misuse entries in the risk register.
- The **Retrieval Engineer** uses Sections 4 and 6–7 to shape the evaluation plan in `decision.md` §3.
- The **Knowledge Architect** uses Section 2 and Section 5 to sanity-check chunk/payload design: each profile's dominant intent should have a clean retrieval path.
