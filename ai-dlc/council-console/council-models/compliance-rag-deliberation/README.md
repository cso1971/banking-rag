# Deliberative council — Compliance RAG (DORA × FINMA 2023/1)

Analytical-only council (Coordinator + Regulatory Domain Analyst + Knowledge Architect + Retrieval Engineer + User-Profile Advocate + Compliance Risk Officer) whose first vertical slice is a **DORA × FINMA 2023/1 operational resilience assistant** built on Qdrant with multilingual hybrid search (dense + sparse) and a multilingual reranker, fed by a markdown corpus of internal procedures.

Same infrastructure as the other council models (Council Console launcher, `CLAUDE.md` shared context, `council-log/` outcomes), but the protocol is a **deliberation variant**: *Layered Deliberation with Lens Pass* — fixed-purpose rounds (Frame → Propose → Cross-examine → Converge) followed by a Lens Pass that re-examines the synthesis through **seven banking profiles** grouped into three bands (Build / Govern / Direct).

## Layout

| Path | Purpose |
|------|---------|
| `CLAUDE.md` | Shared protocol: phase state machine, response format, voting, decision memo template |
| `CONTEXT.md` | Short focal anchor (`@CONTEXT.md` from `CLAUDE.md`) |
| `council.config.json` | **Full-run** config (Phase A→E in one session, `maxRounds: 5`, `model: opus`) |
| `council.config.frame-propose.json` | **Split-run Session 1** config (Phase A+B only, `maxRounds: 2`, `model: opus`) |
| `council.config.cross-converge.json` | **Split-run Session 2** config (Phase C+D+Lens+optional E, `maxRounds: 3`, `model: opus`) |
| `.mcp.json` | Telegram `ask_operator` tool (same as `hub-and-spoke-rag`) |
| `agents/coordinator.md` | Full-run Coordinator prompt (used by `council.config.json`) |
| `agents/coordinator-frame-propose.md` | Session 1 Coordinator prompt (used by `council.config.frame-propose.json`) |
| `agents/coordinator-cross-converge.md` | Session 2 Coordinator prompt (used by `council.config.cross-converge.json`) |
| `agents/{teammate}.md` | Five teammate prompts — **shared by all three configs**, phase-aware by design |
| `.claude/skills/` | `dora-finma-domain`, `banking-compliance-glossary`, `hybrid-rag-retrieval`, `compliance-corpus-design`, `multi-persona-evaluation` |
| `handoffs/phase-b-handoff-TEMPLATE.md` | Authoritative template for the Session 1 → Session 2 handoff artifact |
| `council-log/` | Run output (one subfolder per topic slug, see `.gitkeep`) |

## Run modes

Two ways to run this council. **Use split mode by default.** It works around a known context-budget failure mode where a single Coordinator running all five phases in one session exhausts working memory around Round 3 and ends up fabricating later rounds (see the deliberation summary in any produced `decision.md` for context).

### Split mode (recommended)

Two chained runs of the Council Console:

#### Session 1 — Frame & Propose

- **Config path**: `council-models/compliance-rag-deliberation/council.config.frame-propose.json`
- **Topic**: paste the real topic directly (the full topic you want the council to deliberate on).
- **Outcome**: the `coordinator-frame-propose` agent runs Phase A (Round 1 — Frame) and Phase B (Round 2 — Propose), then writes **`phase-b-handoff.md`** in the run's log folder and stops. It does NOT write `decision.md` or `findings.md`.
- **Expected log files**:
  - `council-log/<session-1-slug>/round-1.md`
  - `council-log/<session-1-slug>/round-2.md`
  - `council-log/<session-1-slug>/phase-b-handoff.md`

Before launching Session 2, open the handoff file and confirm it follows the template (no un-replaced `{{...}}` placeholders, all eight sections present, "Open Tensions for Phase C" populated with concrete items). The handoff's final section (8. Session 2 kickoff instructions) contains the exact topic string to paste into Session 2.

#### Session 2 — Cross-examine, Converge & Lens Pass

- **Config path**: `council-models/compliance-rag-deliberation/council.config.cross-converge.json`
- **Topic**: copy verbatim from section 8.1 of Session 1's `phase-b-handoff.md`. The topic MUST start with `Resume from handoff:` followed by the absolute path of the handoff file. Minimal shape:

  ```
  Resume from handoff:
  council-models/compliance-rag-deliberation/council-log/<session-1-slug>/phase-b-handoff.md

  Continue with Phase C (Cross-examine). Use the "Tentative Cross-Lane
  Alignment Table" and "Open Tensions for Phase C" in the handoff as the
  starting point. Run Phase C, Phase D, and the Lens Pass. If a PROFILE_GAP
  is raised, run the Gap Focus round; otherwise write decision.md.
  ```

- **Outcome**: the `coordinator-cross-converge` agent reads the handoff in its mandatory Step 0, then runs Phase C (Round 1), Phase D (Round 2 with Lens Pass appendix), and — if a `PROFILE_GAP` was raised — Phase E (Round 3 — Gap Focus). Finally it writes **`decision.md`** in this session's log folder.
- **Expected log files** (in a **different** folder, derived from the Session 2 topic slug):
  - `council-log/<session-2-slug>/round-1.md`  (Phase C)
  - `council-log/<session-2-slug>/round-2.md`  (Phase D + Lens Pass appendix)
  - `council-log/<session-2-slug>/round-3.md`  (Phase E — only if PROFILE_GAP was raised)
  - `council-log/<session-2-slug>/decision.md`

The decision memo's "Deliberation summary" section cites both Session 1's slug (for Phases A+B) and this session's slug (for Phases C+D+Lens Pass+optional E).

### Full-run mode (opt-in, may truncate on large topics)

One single run with the original config:

- **Config path**: `council-models/compliance-rag-deliberation/council.config.json`
- **Topic**: paste the real topic directly.
- **Outcome**: the original `coordinator.md` agent attempts Phase A → Phase E and the Lens Pass in a single session, writing `decision.md` at the end.

Use full-run mode only for small / narrow topics (e.g. a decision about a single design element: "pick the embedding model and justify the trade-off"). For the reference-architecture-scope topic recommended below, use split mode.

### Forbidden outcome file in both modes

This council model **never writes `findings.md`**. Both Coordinator variants (full-run and split) explicitly forbid it. If you find a `findings.md` in a run's folder, the Coordinator failed silently; treat that run as invalid and rerun.

## `additionalDirs`

Paths are relative to this folder (the directory containing `council.config.json`):

- `../../../../` — **banking-rag** repository root. Today it contains only `ai-dlc/`; intentionally future-proofed for `corpus/`, `src/`, `Docs/`.

## Roster

| Agent | Lane |
|-------|------|
| Coordinator | Phase state machine A→B→C→D→Lens, synthesis, Lens Pass moderation, decision memo authoring |
| Regulatory Domain Analyst | DORA (Reg. UE 2022/2554 + RTS/ITS), FINMA Circ. 2023/1, authority hierarchy, cross-references, official languages |
| Knowledge Architect | Procedure markdown structure, chunk boundaries, Qdrant payload compliance-aware, cross-reference model (soft vs explicit edges), UUIDv5, versioning |
| Retrieval Engineer | Multilingual embedding (BGE-M3 / multilingual-e5-large / jina-embeddings-v3), sparse (BM25, SPLADE++), fusion (RRF, DBSF), reranker (bge-reranker-v2-m3, jina-reranker-v2-multilingual), Qdrant Query API, evaluation metrics |
| User-Profile Advocate | Matrix of seven profiles (PO, Software Architect, Developer, QA Tester, Compliance Officer, Risk Manager, stakeholder/domain expert); moderates Lens Pass in three bands |
| Compliance Risk Officer | Devil's Advocate tuned on regulatory risk: hallucination on SHALL/SHOULD, outdated RTS, EU-vs-CH jurisdictional confusion, audit trail, PII / banking secrecy in the corpus |

## Protocol summary

```
[Topic]
  │
  ▼
Round 1 — Phase A (Frame)          ← no consensus check; scope-setting per agent
  │
  ▼
Round 2 — Phase B (Propose)        ← each agent in own lane; PROPOSE / ABSTAIN
  │
  ▼
Round 3 — Phase C (Cross-examine)  ← critique across lanes; OBJECT / APPROVE
  │
  ▼
Round 4 — Phase D (Converge)       ← consensus check; APPROVE / OBJECT
  │
  ▼
Lens Pass (post-consensus)         ← Build / Govern / Direct bands; PROFILE_GAP if missing
  │
  ├── gap detected → Round 5 (scope-limited to the gap)
  └── no gap       → decision.md (design memo)
```

See `CLAUDE.md` for the full phase state machine, vote semantics per phase, and Lens Pass rules.

## Recommended opening topic

> Definire l'architettura di riferimento di un RAG `operational-resilience-assistant` che copra DORA (Reg. UE 2022/2554) e FINMA Circ. 2023/1, usando Qdrant con hybrid search dense+sparse multilingua e reranker multilingua, con corpus iniziale costituito da procedure interne in markdown. L'analisi deve pronunciarsi su (1) embedding e sparse, (2) chunking e cross-reference fra procedura ↔ articolo DORA ↔ margin FINMA, (3) schema payload Qdrant per filtri compliance, (4) golden-queries per i sette profili PO/Architect/Dev/QA/Compliance/Risk/Stakeholder, (5) registro rischi regolatori specifici. Nessun piano di implementazione: solo memo di design con trade-off motivati.

## Differences from other models

| Aspect | `hub-and-spoke-rag` | `plan-review-council` | `compliance-rag-deliberation` (this) |
|--------|---------------------|-----------------------|--------------------------------------|
| Output | User stories + AC + tests | User stories + ADO work items | **Design memo** (trade-offs, no backlog) |
| Rounds | 4 (free-form) | 4 (free-form) | 5 total (4 phases + optional Lens Gap round), executed **in two chained sessions** by default (2 + 3) to avoid context-budget truncation |
| Lens pass | No | No | Yes — 7 profiles × 3 bands |
| Domain | EPD Knowledge RAG (healthcare) | Any | Banking compliance (DORA + FINMA 2023/1) |
| Produces artefacts | No (text only) | No (text only) + ADO items | No (analysis only) |
| Devil's Advocate focus | Generic | Generic | Regulatory risk (hallucination, versioning, jurisdiction) |

## When to escalate to an implementation-oriented council

Once `decision.md` is written, surface its *Known unknowns & next topics* section as follow-up topics for:

- `plan-review-council` — if you want to convert the memo into a backlog with Azure DevOps items.
- A future *dispatch* council — if you want to generate the first procedure markdown corpus from the memo's chunking rules.

This council's job ends at the memo. It deliberately **does not** implement.
