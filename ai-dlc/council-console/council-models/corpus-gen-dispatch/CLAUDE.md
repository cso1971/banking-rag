# Corpus Generation Dispatch — Shared Context

> This file is loaded by ALL agents (Orchestrator + Workers).
> It defines the project context, dispatch protocol, and rules that every participant must follow.

@CONTEXT.md

---

## Project Context

This council produces the **RAG-EPD corpus** — a set of categorised Markdown files that the ingestion pipeline (`EpdKnowledge.Ingestion`) chunks, embeds, and upserts into Qdrant. Each file follows strict structural rules so that the `MarkdownChunker` can split content into self-contained retrieval chunks.

The corpus is divided into five categories, each handled by a dedicated worker:

| Category | Worker | Chunker rules | Default Layer |
|----------|--------|--------------|---------------|
| IHE transactions | IHE Worker | One file per transaction; H2 ordered by tier: Overview/Message Structure/Actor Requirements (IheBase), Swiss EPD Constraints (ChEpd), Error Handling (IheBase edge_case), SOAP Reference (ImplShared), C# Resource Builder/Client/Response/Config (ImplCsharp), Kotlin Resource Builder/Client/Response/Config (ImplKotlin) | `standard` |
| FHIR profiles | FHIR Worker | One file per profile/resource; H2: Profile Overview, Must-Support, Extensions, ValueSets, Validation, Examples | `standard` |
| Legal texts | Legal Worker | One file per law/ordinance; H2: thematic article groups | `law` |
| Internal docs | Internal Worker | One file per topic; H2: logical divisions | `shared` |
| Configuration | Config Worker | One file per config domain; H2: grouped parameters | `shared` |

### Source URL precedence (for fetching)

When multiple source URLs are available, fetch priority is:

| Priority | Sources | Role |
|----------|---------|------|
| **1 — Primary** | IHE TF (`profiles.ihe.net`), CH-EPR FHIR IG (`fhir.ch/ig/ch-epr-fhir/`) | Authoritative SHALL/SHOULD/MAY and Swiss national extensions |
| **2 — Secondary** | eHealthSuisse "by example" walkthroughs | Examples and narrative; must not override priority 1 |
| **3 — Tertiary** | Blogs, vendor docs, third-party summaries | Optional context; must be consistent with priority 1 |

### SourceTier content model (6 tiers)

Each H2 chunk is tagged with a `SourceTier` value describing the **type of content**, not just its source URL. The tiers form a precedence hierarchy — lower tiers are more authoritative.

| Tier | `SourceTier` enum | Content scope | Applicable categories |
|------|-------------------|---------------|-----------------------|
| **1** | `IheBase` | Pure IHE TF / FHIR R4 core — no Swiss constraints | IHE, FHIR |
| **2** | `ChEpd` | Swiss EPD extensions, CH-EPR IG, federal laws | IHE, FHIR, Legal |
| **3** | `Authoritative` | eHealthSuisse guides, community docs | IHE, FHIR |
| **4** | `ImplShared` | Language-agnostic impl material (SOAP, XML, config) | IHE, Config, Internal |
| **5** | `ImplCsharp` | C# client implementation patterns | IHE |
| **6** | `ImplKotlin` | Kotlin client implementation patterns | IHE |

**H2 ordering rule**: within each file, H2 sections MUST follow tier order top-to-bottom. Exception: `IheBase` with `ContentType: edge_case` may appear after `ChEpd` sections.

### Qdrant payload keys (must match exactly)

`layer`, `content_type`, `source_file`, `heading_path`, `content_hash`, `title`, `content`, `ingested_at`, `component`, `transaction`, `cross_boundary`, `source_tier`

### Domain enums (never rename)

```
Layer: Multitenant, Shared, Community, Standard, Law
ContentType: Spec, ReferenceImpl, EdgeCase, Decision, Config, Test
SourceTier: IheBase, ChEpd, Authoritative, ImplShared, ImplCsharp, ImplKotlin
```

---

## Dispatch Protocol

This council uses an **Orchestrator + Specialist Workers** pattern (fan-out / fan-in).
Workers do **not** interact with each other; the Orchestrator coordinates all communication.

### Cycle overview

```
Round 1 — Generation:
  Orchestrator reads manifest → partitions by category → dispatches workers in parallel
  Each worker: fetches sources → generates markdown → self-validates → writes files → returns report

Round 2 — Rework (only if validation fails):
  Orchestrator identifies failed files → re-dispatches only the affected workers with error feedback
  If still failing → writes REVIEW- prefixed files and reports to operator
```

### Worker report format

Every worker must return a structured report (not votes — this is not a deliberative council):

```markdown
## {Worker Name} — Generation Report

**Status**: SUCCESS | PARTIAL | FAILED

**Files generated**:
| File | H2 count | ContentTypes | SourceTiers used |
|------|----------|-------------|------------------|
| example.md | 8 | spec, edge_case, reference_impl | IheBase, ChEpd, ImplShared, ImplCsharp |

**Validation issues** (if any):
- `file.md`: description of issue

**Source URLs collected**:
- https://example.com (Tier N, fetched YYYY-MM-DD)

**Cross-references emitted**:
- file.md references FHIR profile `profile-name` (expected in corpus/FHIR/)
```

### Orchestrator validation (cross-category, after fan-in)

Structural (per file):
- H1 count == 1
- H2 count >= 4
- Every H2 has metadata: Transaction / Layer / ContentType / SourceTier
- `SourceTier` value is a valid enum name (`IheBase`, `ChEpd`, `Authoritative`, `ImplShared`, `ImplCsharp`, `ImplKotlin`)
- `SourceTier` is consistent with the category (see SourceTier content model table above)
- H2 sections follow tier order (T1 validation rule from `corpus-validation-rules` skill)
- If `ImplCsharp`/`ImplKotlin` sections exist, Swiss extension URLs from `ChEpd` sections are referenced in implementation sections (T4)
- Layer in file matches expected Layer for the folder
- UTF-8 no BOM, no trailing whitespace
- No residual fenced-markdown wrapping the entire file

Cross-reference:
- Every IHE reference to a FHIR profile has a corresponding file in `corpus/FHIR/`
- Every config reference to a law has a corresponding file in `corpus/legal/`
- No duplicate content_hash across categories
- All manifest transaction IDs have produced at least one file

Completeness:
- All manifest entries produced at least one file
- No category directory is empty
- `resources.md` contains all source URLs with tier and timestamp

---

## Markdown structure rules (all categories)

Every generated file must follow these rules:

1. **One H1** (`# Title`) — sets `docTitle` in the chunker; never more than one.
2. **H2 sections** (`## Heading`) — each becomes a retrieval chunk. Minimum 4 per file.
3. **H3+** headings are included as content within their parent H2 chunk.
4. **Footer metadata** per H2 — each H2 section closes with:
   ```
   Transaction: {id}
   Layer: {standard|multitenant|shared|community|law}
   ContentType: {spec|reference_impl|edge_case|decision|config}
   SourceTier: {IheBase|ChEpd|Authoritative|ImplShared|ImplCsharp|ImplKotlin}
   ```
   All four fields are **mandatory**. `Transaction` may be omitted for non-IHE categories where no transaction applies.
5. **UTF-8 no BOM**, no trailing whitespace, LF line endings.
6. Sections must be **self-contained** — each H2 chunk must be useful standalone for retrieval.

---

## `resources.md` template

The Orchestrator assembles this file from metadata collected by all workers:

```markdown
# Corpus Resources

> Auto-generated by corpus-gen-dispatch council. Do not edit manually.
> Last run: {timestamp}

## IHE Sources

| Resource | URL | Tier | Last fetched | Corpus file |
|----------|-----|------|-------------|-------------|
| ... | ... | ... | ... | ... |

## FHIR Sources

| Resource | URL | Tier | Last fetched | Corpus file |
|----------|-----|------|-------------|-------------|
| ... | ... | ... | ... | ... |

## Legal Sources

| Resource | URL | Tier | Last fetched | Corpus file |
|----------|-----|------|-------------|-------------|
| ... | ... | ... | ... | ... |

## Config Sources

| Resource | URL | Tier | Last fetched | Corpus file |
|----------|-----|------|-------------|-------------|
| ... | ... | ... | ... | ... |

## Internal Sources

| Resource | Origin | Corpus file |
|----------|--------|-------------|
| ... | ... | ... |
```

---

## Differences from the deliberative council (`corpus-gen-cli`)

| Aspect | Deliberative | Dispatch (this council) |
|--------|-------------|------------------------|
| `maxRounds` | 4 | 2 (generate + optional rework) |
| Teammates | Analyst, Architect, QA, Devil's Advocate | 5 domain workers |
| Output per teammate | Vote + analysis text | `.md` files + metadata JSON report |
| Coordinator role | Synthesise, seek consensus | Dispatch, validate, assemble |
| Isolation | not specified | `worktree` per worker |
| Response format | Vote / Reasoning / Details | Generation Report (structured) |

---

## Key references

- `Docs/corpus-generation-pipeline.md` — source tiers, HITL, SOAP/XDS templates, multi-language rules
- `AGENTS.md` — chunking, embedding, Qdrant schema, MCP tools, solution layout
- `scripts/generate-corpus.ps1` — current 22-entry IHE manifest and generation logic
- `manifest.json` (this council) — extended multi-category manifest
