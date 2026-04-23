# Skill: Corpus Validation Rules

> Consolidated validation rules for corpus files. Used by workers (self-check) and by the orchestrator (cross-category validation after fan-in).

---

## Structural Validation (per file)

Every generated Markdown file must pass these checks. Workers run them as self-validation before returning their report; the orchestrator re-runs them after fan-in.

### S1 — Single H1
- Exactly one `# ` line in the file
- It sets `docTitle` in the `MarkdownChunker`
- Must be the first non-empty line

### S2 — Minimum H2 Count
- At least **4** `## ` sections per file
- H2 sections with zero content lines are invalid (the chunker skips them)

### S3 — Footer Metadata
- Every H2 section must close with a metadata block containing:
  ```
  Layer: {value}
  ContentType: {value}
  SourceTier: {value}
  ```
- All three fields are **mandatory** on every H2 section.
- For IHE transaction files, also required: `Transaction: {id}`

### S4 — Valid Enum Values
- `Layer` must be one of: `multitenant`, `shared`, `community`, `standard`, `law`
- `ContentType` must be one of: `spec`, `reference_impl`, `edge_case`, `decision`, `config`, `test`
- `SourceTier` must be one of: `IheBase`, `ChEpd`, `Authoritative`, `ImplShared`, `ImplCsharp`, `ImplKotlin`

### S5 — Layer Consistency
- The `Layer` in each H2 footer must be consistent with the output directory:
  | Directory | Expected Layer |
  |-----------|---------------|
  | `corpus/IHE/` | `standard` or `multitenant` |
  | `corpus/FHIR/` | `standard` |
  | `corpus/legal/` | `law` |
  | `corpus/internal/` | `shared` |
  | `corpus/config/` | `shared`, `standard`, or `multitenant` |

### S6 — Encoding and Formatting
- UTF-8 without BOM
- LF line endings (not CRLF)
- No trailing whitespace on any line
- No residual fenced-markdown wrapping the entire file (e.g., ` ```markdown ... ``` `)

### S7 — Self-Contained Sections
- Each H2 section should be understandable in isolation for retrieval
- Avoid forward references like "as described below" — use the section heading name instead
- Code blocks must include language tags (` ```csharp `, ` ```xml `, etc.)

---

## SourceTier Ordering Validation

### T1 — H2 Order Follows Tier Precedence
- H2 sections must appear in tier order: `IheBase` → `ChEpd` → `Authoritative` → `ImplShared` → `ImplCsharp` → `ImplKotlin`
- Exception: `IheBase` with `ContentType: edge_case` (e.g., Error Handling) may appear after `ChEpd` sections
- Within the same tier, order is at the worker's discretion

### T2 — No Tier Gaps for IHE Files
- IHE transaction files should have at least one `IheBase` section and one `ChEpd` section
- `ImplShared`, `ImplCsharp`, `ImplKotlin` are optional but if `ImplCsharp` exists, `ImplShared` should also exist (shared SOAP/XML context)

### T3 — Implementation Tiers Match Spec
- If a file has `ImplCsharp` or `ImplKotlin` sections, the code patterns must implement the behaviour described in the `IheBase`/`ChEpd` sections of the same file
- The orchestrator cannot verify code correctness but can check that referenced transaction IDs match

### T4 — Implementation Completeness
- If a file has `ImplCsharp` or `ImplKotlin` sections, every Swiss extension URL mentioned in `ChEpd` sections of the same file MUST appear in at least one implementation section (Resource Builder or Configuration)
- Check: extract extension canonical URLs (e.g. `http://fhir.ch/ig/ch-epr-fhir/StructureDefinition/ch-ext-deletionstatus`) from `ChEpd` sections, then verify each URL appears in at least one `ImplCsharp`/`ImplKotlin` section
- Implementation sections SHOULD include cross-reference comments (`// See also: {section title}`) to related chunks
- The orchestrator flags missing extensions but does not reject the file

---

## Cross-Reference Validation (orchestrator only)

These checks run after all workers have completed, across the full corpus.

### X1 — FHIR Profile References
- Every IHE file that references a FHIR profile (e.g., `CH EPR DocumentReference`) must have a corresponding file in `corpus/FHIR/`
- Check: extract profile names from IHE files, verify each has a match in the FHIR manifest entries

### X2 — Legal References
- Every config or IHE file that references a law (e.g., `LDEP Art. 12`, `EPDV §3`) must have a corresponding file in `corpus/legal/`
- The reference should use the format: `LDEP Art. N` or `ODEP Art. N` or `EPDV-EDI Anhang N`

### X3 — No Duplicate Content Hash
- No two chunks across all categories should produce the same `content_hash`
- `content_hash` = SHA-256 of the chunk content text
- Duplicates indicate copy-paste between workers

### X4 — Manifest Completeness
- Every entry in `manifest.json` must have produced at least one output file
- If a manifest entry has `sources: []` (empty), the worker must still generate from internal knowledge or skip with an explicit note in the report

### X5 — No Empty Categories
- Every category directory (`corpus/IHE/`, `corpus/FHIR/`, `corpus/legal/`, `corpus/internal/`, `corpus/config/`) must contain at least one `.md` file after generation

### X6 — resources.md Completeness
- The `resources.md` file must list all source URLs from all workers
- Every URL in `resources.md` must have: tier, last-fetched date, corresponding corpus file

---

## Completeness Validation

### C1 — Transaction Coverage (IHE)
- All 22 IHE transaction IDs from the manifest must have a corresponding file
- Missing transactions are a PARTIAL status, not SUCCESS

### C2 — Profile Coverage (FHIR)
- All 5 FHIR profile IDs from the manifest must have a corresponding file

### C3 — Legal Coverage
- All 3 legal text IDs (LDEP, ODEP, EPDV-EDI) must have a corresponding file

### C4 — cross_boundary Tagging
- Manifest entries with `"cross_boundary": true` must have at least one H2 section in the output file with `cross_boundary: true` in the footer
- Current cross-boundary transactions: ITI-71, ITI-72, ITI-65, ITI-67

---

## Validation Severity

| Severity | Action | Examples |
|----------|--------|----------|
| **ERROR** | File is rejected; worker must rework | S1, S2, S3 (missing mandatory metadata incl. SourceTier), S4 (invalid enum), S6 (BOM/encoding) |
| **WARNING** | File is accepted but flagged in report | T1 (wrong tier order), T4 (missing Swiss extensions in impl sections), S7 (forward references) |
| **INFO** | Logged but no action required | T2 (missing optional tiers like ImplKotlin), X4 (empty sources) |

---

## Worker Self-Validation Checklist

Before returning a Generation Report, every worker must verify:

1. [ ] Each file has exactly 1 H1
2. [ ] Each file has >= 4 H2 sections with content
3. [ ] Every H2 has `Layer`, `ContentType`, and `SourceTier` footer metadata (all mandatory)
4. [ ] `Layer` values match the output directory
5. [ ] `SourceTier` values use valid enum names: `IheBase`, `ChEpd`, `Authoritative`, `ImplShared`, `ImplCsharp`, `ImplKotlin`
6. [ ] `SourceTier` is consistent with the category (e.g. IHE: all 6; FHIR: 1–3; Legal: `ChEpd`; Config/Internal: `ImplShared`)
7. [ ] H2 sections follow tier order (IheBase → ChEpd → Authoritative → ImplShared → ImplCsharp → ImplKotlin)
8. [ ] No trailing whitespace, LF line endings
9. [ ] No fenced-markdown wrapper around entire file content
10. [ ] Code blocks have language tags
11. [ ] If `ImplCsharp`/`ImplKotlin` sections exist, all Swiss extension URLs from `ChEpd` sections appear in at least one implementation section (T4)

If any ERROR-level check fails, the worker must still write the file but set status to `PARTIAL` and describe the issue in the report's **Validation issues** section.
