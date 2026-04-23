---
name: epd-domain-knowledge
description: >-
  Swiss EPD (electronic patient dossier) domain context: three-layer architecture
  (Multitenant / Shared / Community), IHE transactions and profiles relevant to
  the EPD stack (ITI-18/43/57/65/67/68/71/72/78/83/90/103, PPQ-3/4/5, CH:MHD-1),
  Swiss legal framework RS 816.11 (LDEP/ODEP), CH-EPD FHIR IG profiles,
  cross-boundary compliance risks (token propagation, protocol translation,
  community isolation), and corpus categories (IHE, FHIR, legal, internal, config).
  Use when reasoning about requirements, stories, architecture, tests, or
  MCP tool usage for EPD Knowledge RAG — especially anything touching layer
  boundaries, IHE interoperability, or corpus governance.
---

# EPD Domain Knowledge

This skill summarizes **domain context** for the EPD Knowledge RAG council and implementation work. It complements `rag-epd-architecture` (how the RAG is built) with **what the EPD system is**, **where compliance breaks**, and **what the corpus contains**.

Primary references: `Docs/EPD Knowledge RAG.md`, `AGENTS.md`, `Docs/corpus-gen-council-dispatch.md`.

---

## Three-layer architecture

The EPD solution is organized in **three layers**. Failures of IHE conformance often appear **at boundaries between layers**, not inside a single component in isolation.

| Layer | Role | Components | Qdrant `layer` value |
|-------|------|------------|---------------------|
| **Multitenant** | Single portal for multiple communities; security and identity | IdP, XUA, IUA, authorization, SAML2, cross-community claims | `multitenant` |
| **Shared area** | Shared integration components | FHIR Facade, legacy HL7 adapters, ATNA audit, protocol translation | `shared` |
| **Community** | Legally federated; per-community isolation | Community FHIR server, isolated DB, data sovereignty, federation rules | `community` |

Additional `layer` values in the metadata schema: `standard` (IHE base behavior), `law` (Swiss legal text).

### Boundary map

```
Multitenant              Shared area                 Community
(XUA/IUA/SAML2)    →    (FHIR Facade / HL7)    →   (Community FHIR server)
      │                        │                           │
 Token propagation        Protocol translation         Data sovereignty
 Cross-community          XDS ↔ FHIR mapping           Per-community rules
 claim validation         Audit (ATNA)                 Federation compliance
```

When analyzing features, stories, or retrieval metadata, ask: **which layer owns this behavior**, and **which boundary does data or trust cross?**

---

## IHE transactions — project scope

The knowledge base indexes **transactions that are actually implemented or under active design**. This is the authoritative scope for corpus generation and for MCP tools like `GetTransactionContext`.

### Transaction manifest (22 entries)

| Group | Transactions | Default layer | Cross-boundary |
|-------|-------------|---------------|----------------|
| **IUA / OAuth** | ITI-71, ITI-72, ITI-103 | multitenant | yes |
| **Patient identity** | ITI-83, ITI-104, ITI-78, ITI-119 | standard | varies |
| **MHD document** | ITI-65, ITI-67, ITI-68, CH:MHD-1 | standard | no |
| **XDS legacy** | ITI-18, ITI-41, ITI-43, ITI-57 | standard | varies |
| **ATNA / Audit** | ITI-20, ITI-81 | standard | no |
| **mCSD directory** | ITI-90, ITI-130 | standard | no |
| **PPQm privacy** | PPQ-3, PPQ-4, PPQ-5 | multitenant | yes |

### Swiss national profiles

**CH-EPD FHIR Implementation Guide** (`fhir.ch/ig/ch-epr-fhir/`) and related CH-EPD profiles often **override or narrow** generic IHE/FHIR behavior for Switzerland. For Swiss EPD work:

- Prefer **CH-EPD**-grounded chunks over generic IHE spec when both exist and conflict
- Source tier 1 = CH-EPR IG + IHE TF (normative); tier 2 = official walkthroughs; tier 3 = blogs/vendor docs

### What to exclude from the index

- Full FHIR R4 specification (models already know the basics)
- IHE sections for transactions **not** in the manifest above
- Generic .NET patterns (Clean Architecture, CQRS, EF) unless tied to EPD-specific constraints

---

## Swiss law: RS 816.11 (LDEP)

The federal legal framework for the electronic patient dossier:

- **LDEP** (Legge federale sulla cartella informatizzata del paziente) — primary law
- **ODEP** (Ordinanza sulla cartella informatizzata del paziente) — implementing ordinance
- **Allegati UFSP** — technical annexes (OID mappings, format requirements)

Typical RAG use cases:

- Consent, obligations, and constraints that affect how data may be exposed, audited, or shared across communities
- Cross-checking product behavior against legal articles (ingested as thematically grouped H2 blocks, not one-per-article)

**Caveat**: RAG **supports** reasoning with retrieved legal text — it does not replace formal legal review.

---

## Corpus structure and categories

### Current state

```
corpus/
└── standards/          ← 12 IHE transaction spec files (ITI-18..ITI-83)
```

### Target state (dispatch pattern)

The dispatch council pattern (`Docs/corpus-gen-council-dispatch.md`) defines 5 categories, each with a dedicated worker and chunking rules:

```
corpus/
├── IHE/                ← IHE transaction specs (chunker: IHE/FHIR markdown)
├── FHIR/               ← CH-EPR profiles, StructureDefinitions, ValueSets
├── legal/              ← LDEP, ODEP, allegati (chunker: legal text, per-article-group)
├── internal/           ← Architecture docs, ADRs, runbooks, code docs
├── config/             ← OID mappings, endpoint config, TLS, parameters
└── resources.md        ← URL index with source tier, timestamp, corpus file mapping
```

### Layer inference from path

The `MarkdownChunker` infers the `Layer` enum from the corpus subfolder:

| Path prefix | Layer | Notes |
|-------------|-------|-------|
| `standards/` | Standard | Current IHE specs |
| `IHE/` | Standard | Planned: IHE transaction docs |
| `FHIR/` | Standard | Planned: CH-EPR FHIR profiles |
| `legal/` | Law | Legal texts (LDEP, ODEP) |
| `internal/` | Shared | Internal docs, ADRs |
| `config/` | Shared | Planned: configuration docs |
| `community/` | Community | Future: per-community content |
| (default) | Shared | Fallback |

---

## Cross-boundary compliance

Chunks tagged `cross_boundary: true` describe behavior where **two layers meet**. These are the **highest-risk** areas for subtle non-conformance.

| Boundary | What goes wrong | MCP `boundary` value |
|----------|-----------------|---------------------|
| **Token propagation** | Trust or claims not correctly forwarded or validated through XUA/IUA → facades → community services | `token_propagation` |
| **Protocol translation** | Semantic mismatch in XDS ↔ FHIR ↔ HL7 mapping — document metadata, identifiers, error semantics | `protocol_translation` |
| **Community isolation** | Data leaks or wrong tenant routing — queries that should stay within a community boundary | `community_isolation` |

The MCP tool **`VerifyBoundaryCompliance`** filters on these themes. Use it when reviewing or specifying behavior that spans layers.

---

## Content types in the RAG index

| ContentType | Purpose | Typical source |
|-------------|---------|---------------|
| `spec` | Normative specification requirements (SHALL/SHOULD/MAY) | IHE TF, CH-EPR IG, legal articles |
| `reference_impl` | Illustrative implementation guidance, code snippets | Internal docs, client examples |
| `edge_case` | Error conditions, failure modes, unusual flows | Postmortems, known issues |
| `decision` | Architectural decisions (ADRs) | Internal docs, council decisions |
| `config` | Configuration parameters, OIDs, endpoints | Config docs, deployment guides |
| `test` | Test fixtures, validation rules | Test documentation |

---

## Use cases the RAG supports

1. **Standard adherence** — compare implementation to IHE + CH-EPD with both spec and internal context in scope
2. **End-to-end flow validation** — reason about chains like XUA token → ITI-18 → ITI-43 across layers
3. **Operational knowledge** — edge cases, ADRs, Swiss-specific gateway config, IdP/XUA claim mappings per community
4. **Legal compliance context** — retrieve relevant LDEP/ODEP articles when reasoning about data handling constraints

**Out of scope for RAG value**:
- Generic .NET patterns not tied to EPD constraints
- Stale corpus without maintenance — bad retrieval is worse than no retrieval

---

## Actor roles

| Role | Who they are | RAG interaction |
|------|-------------|-----------------|
| **EPD Developer** | Uses MCP tools daily in IDE | `SearchInternalKnowledge`, `GetTransactionContext` for specs and patterns |
| **Knowledge Curator** | Owns what enters the corpus and classification | Runs corpus generation, reviews quality, manages `resources.md` |
| **Platform Engineer** | AKS, Qdrant PVC, CronJob, Docker, VPN | Ingestion schedule, health endpoints, container resources |
| **Team Lead / Reviewer** | Spec compliance and cross-boundary reviews | `GetTransactionContext` + `VerifyBoundaryCompliance` for reviews |

---

## Quick checklist for domain-grounded answers

- [ ] Named the correct **layer** (multitenant / shared / community / standard / law)
- [ ] Named the **IHE transaction** or **CH-EPD** artifact when applicable
- [ ] Flagged **boundary** risk if the change touches two layers or token/audit trails
- [ ] Distinguished **spec** vs **internal implementation** vs **law** (three different content types)
- [ ] Used correct `ContentType` enum value for the context
- [ ] Avoided claiming formal legal sign-off — cite RS 816.11 **text** retrieved, not assumed paraphrase
- [ ] Checked if the transaction is in the 22-entry manifest scope
