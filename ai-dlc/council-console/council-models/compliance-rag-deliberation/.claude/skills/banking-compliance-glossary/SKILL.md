---
name: banking-compliance-glossary
description: >-
  Multilingual glossary (EN / IT / DE / FR) of banking compliance terms relevant to
  DORA and FINMA Circ. 2023/1 — ICT risk, operational resilience, TLPT, third-party
  risk, incident classification, business continuity, cyber, outsourcing. Includes
  synonyms and "false friends" that multilingual embeddings may confuse. Use when the
  Regulatory Domain Analyst or User-Profile Advocate needs to align query vocabulary
  with chunk vocabulary across languages, or when the Compliance Risk Officer wants
  to anticipate cross-lingual ambiguity. NOT authoritative.
---

# Banking compliance glossary (EN / IT / DE / FR)

This skill is **reference material** for cross-lingual query↔corpus alignment. It is not a legal dictionary. For authoritative definitions see the text of DORA (Art. 3 definitions) and FINMA 2023/1.

---

## 1. Core terms

| EN | IT | DE | FR | Notes |
|----|----|----|----|-------|
| ICT risk | Rischio ICT | IKT-Risiko | Risque TIC | DORA Art. 3(5); distinguish from generic "IT risk" |
| ICT-related incident | Incidente connesso alle ICT | IKT-bezogener Vorfall | Incident lié aux TIC | DORA Art. 3(8); narrower than "operational incident" |
| Major ICT-related incident | Incidente grave connesso alle ICT | Schwerwiegender IKT-bezogener Vorfall | Incident majeur lié aux TIC | Threshold defined in DORA RTS on classification |
| Significant cyber threat | Minaccia informatica significativa | Erhebliche Cyberbedrohung | Menace informatique importante | DORA Art. 3(13) |
| Digital operational resilience | Resilienza operativa digitale | Digitale operationelle Resilienz | Résilience opérationnelle numérique | Overall aim of DORA; FINMA uses "operationelle Widerstandsfähigkeit" (see below) |
| Operational resilience | Resilienza operativa | Operationelle Widerstandsfähigkeit | Résilience opérationnelle | FINMA 2023/1 central concept; similar but not identical to DORA's "digital operational resilience" |
| Threat-Led Penetration Testing (TLPT) | Test di penetrazione guidato dalle minacce (TLPT) | Bedrohungsgeleitete Penetrationstests (TLPT) | Tests de pénétration fondés sur les menaces (TLPT) | DORA Capo IV, Art. 26–27 |
| Business continuity management (BCM) | Gestione della continuità operativa | Betriebliche Kontinuität / BCM | Gestion de la continuité d'activité | FINMA 2023/1 dedicated block; DORA treats it as part of ICT risk management |
| ICT third-party service provider | Fornitore terzo di servizi ICT | IKT-Drittdienstleister | Prestataire tiers de services TIC | DORA Art. 3(19); narrower than outsourcing counterparty |
| Critical ICT third-party provider | Fornitore terzo critico di servizi ICT | Kritischer IKT-Drittdienstleister | Prestataire tiers critique de services TIC | Designated under DORA; subject to ESAs oversight |
| Outsourcing | Esternalizzazione / outsourcing | Auslagerung | Externalisation | FINMA Circ. 2018/3 concept, still referenced in 2023/1 interactions |
| Register of information | Registro delle informazioni | Informationsregister | Registre d'information | DORA Art. 28(3); ITS specifies structure |
| Residual risk | Rischio residuo | Restrisiko | Risque résiduel | Post-mitigation risk; central to risk register |
| Risk appetite | Propensione al rischio / appetito al rischio | Risikoappetit / Risikotoleranz | Appétit au risque | Both IT spellings are used; sparse search must handle both |
| Key risk indicator (KRI) | Indicatore chiave di rischio (KRI) | Schlüsselrisikoindikator (KRI) | Indicateur clé de risque (KRI) | |
| Internal control system (ICS) | Sistema dei controlli interni (SCI) | Internes Kontrollsystem (IKS) | Système de contrôle interne (SCI) | |
| Critical or important function | Funzione essenziale o importante | Kritische oder wichtige Funktion | Fonction critique ou importante | DORA Art. 3(22) |
| Impact tolerance | Tolleranza all'impatto | Auswirkungstoleranz | Tolérance d'impact | FINMA 2023/1 resilience-mapping concept |
| Crown jewels / critical data | Dati critici | Kritische Daten | Données critiques | FINMA 2023/1 has a dedicated block on critical data |
| Root cause analysis | Analisi delle cause radice | Ursachenanalyse | Analyse des causes profondes | |
| Incident classification | Classificazione degli incidenti | Vorfallklassifizierung | Classification des incidents | DORA RTS on classification |

---

## 2. Normative verbs (what obligation level a sentence carries)

These matter because a RAG that paraphrases them incorrectly weakens or strengthens an obligation. Multilingual embeddings sometimes blur them.

| EN | IT | DE | FR | Obligation level |
|----|----|----|----|------------------|
| shall | deve / dovrà | hat / muss | doit | Strict obligation |
| must | deve (imperative) | muss | doit | Strict obligation (near synonym of "shall" in regulatory drafting) |
| should | dovrebbe | sollte | devrait | Recommendation / strong guidance |
| may | può | kann / darf | peut | Permission / discretion |
| shall not / must not | non deve | darf nicht / muss nicht | ne doit pas | Strict prohibition |
| should not | non dovrebbe | sollte nicht | ne devrait pas | Strong recommendation against |

**Rule of thumb**: when a corpus chunk is a paraphrase of normative text, the chunk should carry an `obligation_level` facet (`shall` / `should` / `may` / `shall_not` / `should_not` / `narrative`) to prevent paraphrase drift.

---

## 3. False friends and cross-lingual pitfalls

| Term | Pitfall | Guidance |
|------|---------|----------|
| "Control" (EN) vs "controllo" (IT) | "Controllo" in IT often means "check / verification"; "control" in EN means "managerial safeguard". Different nuance in RAG answers. | Keep the EN term when citing an internationally-used framework (COSO, COBIT). |
| "Contingency plan" vs "piano di contingenza" | IT also uses "piano di emergenza"; DE uses "Notfallplan"; FR "plan d'urgence". | Include all variants in the glossary for query expansion. |
| "Stress test" | Used identically across EN/IT/FR; DE uses "Stresstest". No translation pitfall. | Expect users to use EN even in IT/DE/FR contexts. |
| "Outsourcing" vs "Auslagerung" vs "esternalizzazione" | "Auslagerung" is narrower in FINMA usage than colloquial "outsourcing". | Use FINMA-authored term when citing FINMA. |
| "Operational resilience" vs "operationelle Widerstandsfähigkeit" | FINMA 2023/1 specifically uses the DE term; translating back to EN as "operational resilience" is acceptable but loses nuance (Widerstandsfähigkeit ≈ capacity to withstand). | Flag when the answer relies on that nuance. |
| "Disruption" vs "interruzione" vs "Störung" vs "perturbation" | DE "Störung" is broader than EN "disruption"; includes "malfunction". | Prefer DORA/FINMA term of the citing regulation. |
| "Reporting" (EN) vs "reportistica" (IT) vs "Meldung" (DE) | "Meldung" in FINMA context often means **notification to the regulator**, not internal reporting. | Disambiguate via the context noun: "incident reporting", "cyber incident notification", etc. |
| "Testing" | DORA distinguishes "testing" (general) from "advanced testing" (TLPT). | Preserve the qualifier in chunks. |

---

## 4. Query-expansion hints (for sparse / BM25)

When a query lands in one language, the following expansions are usually safe:

- `ICT risk` ↔ `rischio ICT` ↔ `IKT-Risiko` ↔ `risque TIC`
- `operational resilience` ↔ `resilienza operativa` ↔ `operationelle Widerstandsfähigkeit` ↔ `résilience opérationnelle`
- `incident reporting` ↔ `segnalazione incidenti` ↔ `Vorfallmeldung` ↔ `notification d'incident`
- `third-party risk` ↔ `rischio di terze parti` ↔ `Drittparteienrisiko` / `Risiko aus Drittbeziehungen` ↔ `risque tiers`

**Warning**: expansion is not a substitute for multilingual dense embeddings; use it as a **fallback** for sparse retrieval when the query and corpus are in different languages.

---

## 5. Profile-specific vocabulary snapshots

| Profile | Vocabulary they naturally use |
|---------|-------------------------------|
| Product Owner | "feature", "capability", "deliverable", "deadline", "MVP", "definition of done" |
| Software Architect | "capability", "component", "boundary", "non-functional", "ADR", "SLA", "SLO" |
| Developer | "retry", "timeout", "circuit breaker", "idempotent", "contract", "endpoint", "observability" |
| QA Tester | "acceptance criteria", "given/when/then", "coverage", "regression", "scenario" |
| Compliance Officer | "obligation", "SHALL", "evidence", "gap assessment", "scope", "recital", "margin number" |
| Risk Manager | "residual risk", "likelihood", "impact", "KRI", "reporting window", "loss event" |
| Other stakeholder / domain expert | domain-specific (e.g. "payment services", "trade finance"), plus plain-language versions of the above |

---

## 6. How this skill is meant to be used

- The **Regulatory Domain Analyst** uses Sections 1–3 to anchor citations and spot cross-lingual pitfalls.
- The **User-Profile Advocate** uses Section 5 to build realistic golden queries per profile in multiple languages.
- The **Retrieval Engineer** uses Section 4 to decide whether query-expansion for sparse is in scope.
- The **Compliance Risk Officer** uses Section 2 (normative verbs) to surface "paraphrase drift" risk in retrieved chunks.
