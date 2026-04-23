---
name: dora-finma-domain
description: >-
  Domain reference for DORA (Regolamento UE 2022/2554 on digital operational resilience
  for the financial sector, plus related RTS/ITS) and FINMA Circular 2023/1 on operational
  risks and resilience for banks. Covers high-level structure (DORA Capi I–VIII, FINMA
  margin-number sections), authority hierarchy, language/version precedence, and a
  cross-reference map of DORA pillars (ICT risk, incident reporting, resilience testing,
  third-party risk) against FINMA 2023/1 sections. Use when the Regulatory Domain Analyst
  or Compliance Risk Officer needs to cite a specific article/margin or discuss scoping,
  multilingual precedence, or versioning. NOT authoritative — always verify on the
  Official Journal of the EU (eur-lex.europa.eu) for DORA and on finma.ch for FINMA 2023/1.
---

# DORA × FINMA 2023/1 — Domain reference

This skill is **reference material for deliberation**, not a source of truth. The only authoritative sources are:

- **DORA** — Regolamento (UE) 2022/2554, plus Delegated / Implementing Regulations (RTS/ITS) — published on [eur-lex.europa.eu](https://eur-lex.europa.eu).
- **FINMA Circular 2023/1** — published on [finma.ch](https://www.finma.ch) (German authoritative; FR/IT/EN translations available).

Whenever this skill and the official text diverge, the text wins and the council must flag the divergence.

---

## 1. DORA — high-level structure

DORA is a **directly applicable EU regulation** entered into application on **17 January 2025**. It targets banks, investment firms, payment institutions, insurers, crypto-asset service providers, crowdfunding service providers, and critical ICT third-party service providers.

### Chapters (Capi)

| Capo | Subject (EN) | Subject (IT) |
|------|--------------|--------------|
| **I** | General provisions, scope, definitions, proportionality | Disposizioni generali, ambito di applicazione, definizioni, proporzionalità |
| **II** | ICT risk management | Gestione dei rischi ICT |
| **III** | ICT-related incident management, classification, reporting | Gestione, classificazione e segnalazione degli incidenti ICT |
| **IV** | Digital operational resilience testing, including Threat-Led Penetration Testing (TLPT) | Test di resilienza operativa digitale, inclusi i test TLPT |
| **V** | Managing ICT third-party risk; oversight of critical ICT third-party service providers | Gestione del rischio ICT da terzi; vigilanza sui fornitori critici |
| **VI** | Information-sharing arrangements | Meccanismi di scambio di informazioni |
| **VII** | Competent authorities | Autorità competenti |
| **VIII** | Delegated acts, final provisions | Atti delegati, disposizioni finali |

### Key RTS/ITS families (Level 2)

The Level-2 text family is large and evolves. Canonical families (verify current status on eur-lex):

- **RTS on ICT risk management framework** (Art. 15, 16 DORA).
- **RTS/ITS on ICT-related incident classification and reporting** (Art. 18, 20).
- **RTS on TLPT specifications** (Art. 26, 27).
- **RTS on policies / contractual arrangements with ICT third-party providers** (Art. 28, 30).
- **ITS on the register of information on ICT third-party contractual arrangements** (Art. 28(3)).

Always state whether an RTS is **draft, adopted, or applicable**, and the date.

### Official languages

DORA exists in all 24 EU official languages, **equally authentic**. For this council the working set is **IT / DE / FR / EN**. A citation in one language is valid; when the chunk is in a different language than the query, the retrieval/answer must surface the language to the user.

---

## 2. FINMA Circular 2023/1 — high-level structure

**FINMA Circular 2023/1** "Operational risks and resilience — banks" consolidates the previous Circ. 2008/21 and related guidance. Effective from **1 January 2024**, with transition provisions for specific requirements (e.g. operational resilience mapping and testing deadlines).

Organised in **margin numbers (Randziffern, "Rz.")**, grouped by thematic blocks (exact numbering subject to revision; verify on finma.ch):

| Thematic block (EN) | Thematic block (DE) |
|---------------------|---------------------|
| Scope and principles | Geltungsbereich und Grundsätze |
| Governance of operational risk | Governance des operationellen Risikos |
| ICT risk management | IKT-Risikomanagement |
| Cyber risk management | Cyberrisiko |
| Management of critical data | Umgang mit kritischen Daten |
| Business continuity management (BCM) | Betriebliche Kontinuität (BCM) |
| Management of operational resilience | Management der operationellen Widerstandsfähigkeit |
| Outsourcing / third-party risk | Auslagerung |

### Language policy

- **DE is authoritative** for FINMA 2023/1.
- FR / IT / EN translations are provided as non-authoritative aids.
- Any answer that cites FINMA 2023/1 in FR/IT/EN SHOULD make this explicit.

---

## 3. Authority hierarchy (what beats what)

From strongest to weakest, for a Swiss bank with EU exposure:

1. **EU Regulation directly applicable** (DORA) — for entities in EU scope.
2. **EU Delegated / Implementing Regulations** (DORA RTS/ITS) — once adopted and in force.
3. **Swiss federal law** (LBCR / BankG, LFINMA / FINMAG, LIsFi / FinfraG, etc.).
4. **FINMA ordinances** (OBCR, OFINMA, etc.).
5. **FINMA circulars** (Circ. 2023/1 and related).
6. **Internal bank policies and procedures**.
7. **Standards and guidelines** (BCBS, ISO 27001, NIST CSF, IIF) — referenced as good practice; not binding in isolation.

A procedure that references a circular alone is weaker evidence than one that references a regulation; the RAG should expose the `authority_level` so the consumer can weight it.

---

## 4. DORA pillars × FINMA 2023/1 — cross-reference map (indicative)

This map is **indicative** for design purposes. It is not a legal opinion. Refine from the official texts during deliberation.

| DORA pillar (Capo) | FINMA 2023/1 thematic block(s) | Overlap | Divergence to flag |
|--------------------|-------------------------------|---------|--------------------|
| **Capo II — ICT risk management** (Art. 5–16) | ICT risk management, Cyber risk management, Governance of operational risk | Framework, roles, risk appetite, controls | FINMA requires bank-specific governance language; DORA sets the EU baseline with RTS detail |
| **Capo III — ICT-related incident management** (Art. 17–23) | ICT risk management (incident handling), Cyber risk management | Classification, root-cause, lessons learnt | DORA RTS define **major incident** thresholds and **mandatory reporting windows** to competent authorities; FINMA uses its own reporting regime (e.g. cyber incident reporting to FINMA) |
| **Capo IV — Resilience testing** (Art. 24–27) | Management of operational resilience, BCM | Scenario testing, BCM exercises | DORA introduces **TLPT** under strict conditions; FINMA 2023/1 has its own resilience mapping + testing expectations with defined milestones |
| **Capo V — ICT third-party risk** (Art. 28–44) | Outsourcing / third-party risk | Due diligence, contractual clauses, register | DORA creates the **critical ICT third-party oversight regime** (ESAs-led); FINMA outsourcing expectations remain via Circ. 2018/3 and Circ. 2023/1 interactions |
| **Capo VI — Information sharing** (Art. 45) | Cyber risk management (threat intel) | Voluntary cyber threat intel sharing | FINMA encourages but does not mandate in the same way |
| **Capo VII — Competent authorities** | — | Supervision, cooperation | Swiss entities typically supervised by FINMA; dual scope arises through EU branches or group structures |

### Scoping: who is in scope for what

| Entity type | DORA? | FINMA 2023/1? |
|-------------|-------|---------------|
| Swiss bank, purely domestic | No (except indirectly via ICT providers) | Yes |
| Swiss bank with EU branch/subsidiary | Yes for the EU entity; group-level interactions | Yes for the Swiss parent |
| EU bank operating in Switzerland | Yes (home state) | Yes (host-state rules via FINMA) |
| Critical ICT third-party provider serving EU financial entities | Direct ESAs-led oversight under DORA | Indirect via outsourcing relationships |

---

## 5. Citation formats for the corpus

The corpus and the RAG should use the following canonical formats (deliberated and refined by the council):

| Source | Canonical citation | Example |
|--------|---------------------|---------|
| DORA article | `DORA Art. <num>(<para>)(<letter>)` | `DORA Art. 8(3)(b)` |
| DORA recital | `DORA Cons. <num>` | `DORA Cons. 25` |
| DORA RTS/ITS | `DORA RTS <subject-slug> (<CELEX-id>)` | `DORA RTS incident-classification (C(2024)1234)` |
| FINMA Circ. 2023/1 margin | `FINMA 2023/1 Rz. <num>[.<sub>]` | `FINMA 2023/1 Rz. 42.1` |
| FINMA Circ. 2023/1 block | `FINMA 2023/1, <block-slug>` | `FINMA 2023/1, ICT-Risikomanagement` |
| Internal procedure | `<procedure_id> §<section>` | `OPRES-POL-001 §3.2` |

---

## 6. Common failure modes (for the Compliance Risk Officer)

- **Citing an RTS that is still in draft** as if adopted.
- **Citing FINMA 2023/1 Rz. numbers from the pre-2024 Circ. 2008/21** that do not exist in the new circular.
- **Using the English FINMA translation verbatim** without flagging that DE is authoritative.
- **Collapsing DORA and FINMA into "the regulation"** and losing the distinction between directly applicable EU law and Swiss circular expectations.
- **Answering about ICT third-party risk without distinguishing EU DORA oversight from FINMA outsourcing regime**.

---

## 7. How this skill is meant to be used

- The **Regulatory Domain Analyst** uses it to recall DORA chapter scope and FINMA margin blocks, and to build the citation schema proposal in Phase B.
- The **Compliance Risk Officer** uses Section 6 to seed their risk register.
- The **Coordinator** uses Section 3 and Section 4 when synthesising to ensure the memo preserves authority hierarchy and jurisdictional clarity.
- The **Knowledge Architect** and **User-Profile Advocate** can read Section 5 to align payload fields and golden queries with the canonical citation formats.
