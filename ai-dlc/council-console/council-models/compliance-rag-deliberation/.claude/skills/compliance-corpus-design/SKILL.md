---
name: compliance-corpus-design
description: >-
  Reference material for designing a markdown-first, compliance-aware corpus for a
  banking RAG — authoring template (H1 / H2 / H3 / chunk footer metadata), chunking
  rules, payload schema (jurisdiction, authority_level, regulation_id, article_or_margin,
  effective_date, language, audience, owner_role, procedure_id, cross_refs), cross-
  reference model (soft cites vs explicit edges), deterministic IDs via UUIDv5, and
  versioning by effective_date. Use when the Knowledge Architect designs the corpus,
  when the Regulatory Domain Analyst defines citation fields, or when any teammate
  needs to check that a chunk is self-contained and citeable. NOT authoritative —
  the regulatory text always wins over corpus conventions.
---

# Compliance corpus design

This skill is **reference material** for the knowledge-representation lane. It is opinionated but every element is open to deliberation; the council decides what lands in `decision.md`.

---

## 1. Design goals

A banking compliance corpus must simultaneously satisfy:

1. **Chunk self-containment** — each retrieval chunk is usable standalone, with all the context and citations a consumer (human or agent) needs.
2. **Citation fidelity** — every compliance claim can be traced to its regulatory source at the right granularity (DORA article + paragraph + letter, or FINMA margin number).
3. **Cross-reference integrity** — procedure → regulation, regulation → related regulation, procedure → procedure, all traversable.
4. **Version awareness** — effective-date semantics: "what was required at time T?" is a first-class query.
5. **Deterministic ingestion** — same input, same IDs, same chunks; re-ingestion is idempotent.
6. **Multi-audience reuse** — the same chunk can serve multiple profiles via payload facets, not parallel chunks.

---

## 2. Markdown template for internal procedures

Every procedure file follows the same shape.

### File header (frontmatter, optional)

```yaml
---
procedure_id: OPRES-POL-001
title: Operational Resilience Policy
owner_role: Head of Operational Risk
effective_date: 2025-01-01
version: 1.2
language: en
authority_level: internal
jurisdiction: EU+CH
regulation_refs:
  - DORA Art. 5
  - DORA Art. 6(1)
  - FINMA 2023/1 Rz. 12
  - FINMA 2023/1 Rz. 40.1
audience:
  - Product Owner
  - Software Architect
  - Developer
  - QA Tester
  - Compliance Officer
  - Risk Manager
---
```

### Body structure

```markdown
# <H1: Procedure title>                  ← one per file; becomes `docTitle`

<optional top-level abstract, <= 200 words, narrative>

## <H2: Section 1>                        ← each H2 becomes a retrieval chunk

<chunk body: layered information>
 - 1-line TL;DR
 - Detail (2–8 paragraphs)
 - Bullet list of testable behaviors if applicable
 - Citations inline (canonical form; see dora-finma-domain skill)

### <H3: optional subsection>             ← folded into parent H2 chunk

<subsection body>

---
Transaction: <optional, usually empty for procedures>
Audience: Product Owner, Compliance Officer, Risk Manager
ObligationLevel: shall
AuthorityLevel: internal
RegulationRefs: DORA Art. 5; FINMA 2023/1 Rz. 12
EffectiveDate: 2025-01-01
Version: 1.2
Language: en
---

## <H2: Section 2>
...
```

### Rules

1. **One H1 per file**. Never more than one.
2. **Each H2 becomes a retrieval chunk**. H3 sections fold into the parent H2.
3. **Minimum 4 H2 sections** per file, so the file is worth indexing as a unit.
4. **Chunk footer metadata** (the `--- ... ---` block after each H2) is mandatory. Fields:
   - `Audience` — subset of the seven profiles served by this chunk.
   - `ObligationLevel` — one of `shall | should | may | shall_not | should_not | narrative`.
   - `AuthorityLevel` — one of `regulation | delegated_act | circular | guideline | internal`.
   - `RegulationRefs` — semicolon-separated canonical citations (see `dora-finma-domain` skill).
   - `EffectiveDate` — ISO date.
   - `Version` — semver-like string.
   - `Language` — ISO 639-1 code.
5. **UTF-8, no BOM, LF line endings, no trailing whitespace**.
6. Every chunk's body must be **intelligible standalone** — do not rely on earlier H2s for context.

---

## 3. Payload schema (for Qdrant)

Derived from frontmatter + footer metadata. Lowercase snake_case.

| Payload field | Source | Type | Filterable? | Purpose |
|---------------|--------|------|-------------|---------|
| `procedure_id` | frontmatter | string | yes | Stable identifier of the procedure |
| `jurisdiction` | frontmatter | string (`EU` / `CH` / `EU+CH` / `internal`) | yes | Jurisdictional scope |
| `authority_level` | footer | string (regulation / delegated_act / circular / guideline / internal) | yes | Authority weight |
| `regulation_id` | footer derived | string list | yes | e.g. `DORA`, `FINMA-2023-1`, `INTERNAL-OPRES-POL` |
| `article_or_margin` | footer derived | string list | yes (keyword) | Precise citation tokens |
| `effective_date` | frontmatter | datetime | yes (range) | When the content applies from |
| `version` | frontmatter | string | yes | Human-readable version tag |
| `language` | frontmatter | string (ISO 639-1) | yes | Chunk language |
| `audience` | footer | string list (7 profiles) | yes (multi-value) | Which profiles this chunk serves |
| `owner_role` | frontmatter | string | yes | Business owner of the content |
| `obligation_level` | footer | string enum | yes | Normative force of the chunk |
| `cross_refs` | footer derived | list of `{ target_type, target_id, relation }` | optional | Explicit edges to other chunks / regulations |
| `source_file` | derived | string | no | Informational |
| `heading_path` | derived | string list | no | Informational (H1 → H2 path) |
| `content_hash` | derived | string | no | Dedup |
| `ingested_at` | derived | datetime | no | Informational |
| `title` | derived | string | no | H2 text |

### Obligation level enum

`shall | should | may | shall_not | should_not | narrative`

Maps to the normative verbs in the `banking-compliance-glossary` skill. Set `narrative` when the chunk is pure background with no normative force.

---

## 4. Cross-reference model

Two mechanisms, not mutually exclusive:

### 4.1 Soft cites (inline text)

Canonical citation forms appear inside the chunk body and in `RegulationRefs`. Example:

```
The bank SHALL establish an ICT risk management framework (DORA Art. 5) and
document it as part of its operational risk governance (FINMA 2023/1 Rz. 12).
```

- **Pros**: cheap, readable, works without extra infrastructure.
- **Cons**: fragile on updates (a renumbered margin breaks text); no structured traversal at retrieval time.

### 4.2 Explicit edges (`cross_refs` payload)

A structured edge list on the chunk payload:

```json
"cross_refs": [
  { "target_type": "regulation",  "target_id": "DORA Art. 5",             "relation": "implements" },
  { "target_type": "regulation",  "target_id": "FINMA 2023/1 Rz. 12",     "relation": "implements" },
  { "target_type": "procedure",   "target_id": "OPRES-POL-002 §2.1",      "relation": "depends_on" },
  { "target_type": "procedure",   "target_id": "OPRES-POL-003 §4",        "relation": "referenced_by" }
]
```

- **Relations** (suggested set): `implements | derives_from | depends_on | referenced_by | supersedes | superseded_by | related_to`.
- **Pros**: traversable at retrieval time (optional multi-hop retrieval); filterable.
- **Cons**: needs authoring discipline; slightly heavier payload; may need a dedicated edges collection if multi-hop becomes central.

### 4.3 Recommendation for v1

Start with **soft cites** for all chunks, plus **explicit `cross_refs` as a list** on a short list of relation types (`implements`, `depends_on`, `supersedes`/`superseded_by`). Revisit if retrieval needs multi-hop.

---

## 5. Deterministic IDs (UUIDv5)

```
id = uuid5(
    namespace = fixed_banking_rag_namespace_uuid,
    name      = procedure_id + "::" + heading_path + "::" + language + "::" + version,
)
```

Where:

- `procedure_id` is from frontmatter.
- `heading_path` is the `/`-joined path of H1 and the chunk's H2 (e.g. `Operational Resilience Policy/ICT Risk Management Framework`).
- `language` is ISO 639-1.
- `version` is the frontmatter version.

Effects:

- Re-ingestion is idempotent: same content produces the same ID.
- Version bumps create **new** chunks (preserving the old ones); `effective_date` filters select the right timeline slice.
- Moving a section to a different heading renames the chunk (breaks identity) — a renaming policy must exist.

---

## 6. Versioning and effective-date semantics

Two orthogonal axes:

1. **Procedure version** (e.g. `1.2 → 2.0`): new chunks, new IDs, new `effective_date`. Old chunks remain in the index with their old `effective_date` for "as-of-date" queries.
2. **Regulation version** (DORA RTS adoption, FINMA circular revision): the `regulation_refs` footer value changes. Old chunks may need a new version or a `supersedes` edge.

### "As of date T" query

When the caller wants the state at date T, the retrieval filter adds `effective_date <= T` and excludes chunks with `supersedes` edges from any chunk with `effective_date <= T`.

### Corpus snapshot policy

To make answers reproducible over time, keep **immutable snapshots** of the corpus (e.g. by tagging the git repo of procedures). The Qdrant collection keyed to a snapshot can be a named alias.

---

## 7. Language policy

Three options, to be chosen by the council:

| Option | Description | Pros | Cons |
|--------|-------------|------|------|
| A — monolingual corpus + multilingual queries | Authors write in one language (e.g. EN); rely on multilingual embedding for cross-lingual query | Cheapest to author and maintain | Sparse recall suffers for non-English queries; answer language may not match query |
| B — per-language authored corpus | Each procedure exists in each target language; `language` field per chunk | Highest quality per language | Triples authoring cost; translation drift risk |
| C — hybrid | Authoritative language + machine-translated companions | Middle ground | Needs clear authority marker (`authoritative: true/false`) |

Recommendation for v1: **Option A** for procedures (EN or the team's working language), **Option C** if a single target language must be fully supported (e.g. IT for a Ticino branch).

---

## 8. Corpus hygiene rules

- No **PII / customer data** in chunks. Ingestion-time DLP scan.
- No **secrets** (credentials, API keys, private URLs).
- No **unstewarded drafts** — every chunk has an `owner_role`.
- No **machine-generated summaries** presented as procedures; summaries, if kept, are tagged `obligation_level: narrative` and `authority_level: internal`.

---

## 9. How this skill is meant to be used

- The **Knowledge Architect** uses Sections 2–7 to compose the Phase B proposal.
- The **Regulatory Domain Analyst** uses Section 3 to agree on citation fields with the Architect.
- The **Retrieval Engineer** uses Section 3 to validate which payload fields will need indexes (see `hybrid-rag-retrieval` skill Section 6).
- The **Compliance Risk Officer** uses Section 6 (versioning) and Section 8 (hygiene) to audit corpus governance proposals.
