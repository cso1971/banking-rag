---
name: Corpus Generation Domain
description: Deep knowledge of the PowerShell corpus generation script, its pipeline stages, manifest structure, system prompt, validation rules, and output conventions.
used_by: Architect, Product Analyst
---

# Corpus Generation Domain — Skill

This skill documents the behavior of `scripts/generate-corpus.ps1` and the corpus generation pipeline so that agents can reason precisely about feature parity, migration risks, and improvement opportunities when converting to .NET.

---

## Script overview

`scripts/generate-corpus.ps1` is an 830-line PowerShell script that generates RAG corpus markdown files for IHE EPD transactions. It is the **authoritative source** for behavior that the .NET CLI must replicate.

### CLI parameters

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `$Transaction` | string | `"all"` | Specific transaction ID or "all" |
| `$Force` | switch | `$false` | Overwrite existing files |
| `$DryRun` | switch | `$false` | Preview without writing |
| `$ApiKey` | string | `$env:ANTHROPIC_API_KEY` | Anthropic API key |
| `$Model` | string | `"claude-opus-4-5"` | Claude model name |
| `$OutputDir` | string | `corpus\standards` (relative to repo root) | Output directory |
| `$MaxTokens` | int | `4096` | Max tokens in Claude response |

---

## Transaction manifest

22 entries, each a PowerShell hashtable with these fields:

| Field | Type | Required | Purpose |
|-------|------|----------|---------|
| `Id` | string | yes | Transaction identifier (e.g. "ITI-71", "PPQ-3", "CH:MHD-1") |
| `Name` | string | yes | Human-readable name |
| `OutputFile` | string | yes | Target filename (e.g. "iti71-get-access-token.md") |
| `ChEprUrl` | string/null | no | CH-EPR FHIR IG page URL (tier 1 primary) |
| `IheBaseUrl` | string/null | no | IHE base or supplementary spec URL |
| `FewShotFile` | string | yes | Existing corpus file used as few-shot example |
| `DefaultLayer` | string | yes | Default layer hint ("multitenant", "standard") |
| `CrossBoundaryDefault` | bool | yes | Whether transaction crosses layer boundaries |

### Transaction groups

| Group | Transactions | Default layer |
|-------|-------------|---------------|
| IUA / OAuth | ITI-71, ITI-72, ITI-103 | multitenant |
| Patient identity | ITI-83, ITI-104, ITI-78, ITI-119 | standard |
| MHD document | ITI-65, ITI-67, ITI-68, CH:MHD-1 | standard |
| XDS legacy | ITI-18, ITI-41, ITI-43, ITI-57 | standard |
| ATNA / Audit | ITI-20, ITI-81 | standard |
| mCSD directory | ITI-90, ITI-130 | standard |
| PPQm privacy | PPQ-3, PPQ-4, PPQ-5 | multitenant |

---

## Pipeline stages

### 1. Scraping (`Get-PageContent`)

```
Input:  URL (string), timeout 30s
Output: raw HTML (string) or empty on failure
```

- Uses `Invoke-WebRequest -UseBasicParsing`
- Sets `User-Agent: Mozilla/5.0 (compatible; EPD-CorpusGen/1.0)`
- On failure: writes warning, returns empty string (does NOT throw)
- Script continues with available content even if one URL fails

### 2. HTML-to-text conversion (`ConvertTo-CleanText`)

```
Input:  raw HTML (string)
Output: clean text (string) — markdown-ish format
```

Processing steps (in order):
1. Extract `<body>` content
2. Remove boilerplate tags: nav, header, footer, script, style, aside, noscript, svg
3. Remove HTML comments
4. Convert headings (h1→`# `, h2→`## `, h3→`### `, h4→`#### `, h5→`##### `)
5. Convert code blocks (`<pre><code>` → triple backtick)
6. Convert inline code (`<code>` → backtick)
7. Convert table cells (`<th>`, `<td>` → `| content `)
8. Convert table rows (`<tr>` → newline + pipe)
9. Convert list items (`<li>` → `- `)
10. Convert paragraphs (`<p>` → newlines)
11. Convert line breaks (`<br>` → newline)
12. Strip remaining HTML tags
13. Decode HTML entities (`System.Web.HttpUtility.HtmlDecode` with regex fallback)
14. Normalize whitespace (CRLF→LF, spaces, blank lines)

**Critical**: This conversion is **regex-based** in the script. The .NET version may use a DOM parser (HtmlAgilityPack) which could produce slightly different output.

### 3. Content assembly

```
Input:  primary text (CH-EPR), supplementary text (IHE), transaction metadata
Output: combined raw content (string)
```

Logic:
- If `ChEprUrl` was fetched: prepend `=== CH-EPR FHIR IG (Swiss extension) ===`
- If `IheBaseUrl` was fetched: append `=== IHE BASE SPECIFICATION ===`
- If neither URL produced content: fallback message using model knowledge

Few-shot loading:
- Load `FewShotFile` from output directory
- If file exists: include as `=== FEW-SHOT EXAMPLE ===` in user message
- If file doesn't exist: log warning, continue without example

### 4. LLM enrichment (`Invoke-ClaudeEnrichment`)

```
Input:  raw content, few-shot content, transaction entry
Output: enriched markdown (string)
```

API call structure:
- Endpoint: `https://api.anthropic.com/v1/messages`
- Method: POST
- Headers: `x-api-key`, `anthropic-version: 2023-06-01`, `content-type: application/json`
- Body: `{ model, max_tokens, system: <system_prompt>, messages: [{ role: "user", content: <user_message> }] }`
- Timeout: 180 seconds
- Response: extract `response.content[0].text`
- Post-processing: strip accidental `` ```markdown `` and `` ``` `` fences

User message structure:
```
Transaction: {Id} -- {Name}
Default layer hint: {layer}
Cross-boundary default: {crossBoundary}

=== PRIMARY SOURCE: CH-EPR FHIR IG (Swiss national extension) ===
{scraped content}

=== FEW-SHOT EXAMPLE (existing corpus file -- follow this format exactly) ===
{few-shot content}

---

Generate the RAG corpus markdown for transaction {Id} -- {Name}.
Output ONLY the markdown content. No preamble, no explanation, no code fence wrapper.
```

### 5. Validation (`Test-CorpusOutput`)

```
Input:  generated content (string)
Output: bool (valid/invalid) + warning messages
```

Checks:
- H1 count (`^# `) must equal 1
- H2 count (`^## `) must be >= 4
- Transaction annotation count (`^Transaction:\s*\S`) must be >= H2 count
- At least one `^Layer:\s*\S` annotation
- At least one `^ContentType:\s*\S` annotation

On validation failure: writes warnings, returns false. Pipeline continues but uses `REVIEW-` prefix.

### 6. File writing (`Write-CorpusFile`)

```
Input:  path, content, isDryRun, isForce
Output: bool (wrote/skipped)
```

Behavior:
- **Dry run**: print content to console with separator lines, return true
- **File exists + no force**: print skip message, return false
- **Write**: create directory if needed, write UTF-8 no BOM, return true
- **Validation failure**: filename gets `REVIEW-` prefix (e.g. `REVIEW-iti71-get-access-token.md`)

---

## System prompt

The system prompt (~100 lines, single-quoted here-string) defines:

### EPD architecture context
- Three-layer model (Multitenant, Shared, Community)
- Key failure points at boundaries
- EPD-SPID format
- Roles and purpose-of-use

### Output format rules
- H1: document title only, format `# IHE {ID} {Name}`
- H2: one RAG chunk each, 5–8 per file
- Every H2 must end with metadata: Transaction, Layer, ContentType
- `cross_boundary: true` only at layer boundaries
- No markdown fences around output
- Output ONLY markdown

### Layer values
- `standard` — base IHE behavior
- `multitenant` — entry layer (auth, IdP, routing)
- `shared` — adapter (protocol translation, XCA)
- `community` — isolated per-community
- `law` — Swiss law text

### ContentType values
- `spec` — specification requirements
- `edge_case` — error conditions, failure modes
- `decision` — architectural decision
- `config` — configuration parameters
- `reference_impl` — reference implementation guidance

### Quality requirements
1. Each H2 self-contained
2. CH-EPD-specific focus
3. Concrete values (OIDs, HTTP codes, claim names, FHIR paths)
4. Action-oriented section names
5. One file = one transaction
6. 4–8 H2 sections

---

## Console output behavior

The script provides colored console output:
- White: transaction header with index (`[1/22] ITI-71 Get Access Token [NEW]`)
- Green: success messages (scraping OK, Claude OK, validation OK, written)
- Yellow: skip messages (file exists), validation warnings, REVIEW prefix
- Red: errors (scraping failed, Claude error)
- Cyan: dry-run output, new file written
- DarkGray: informational (few-shot example, no supplementary URL)

Summary line: `Done.  Written: N  |  Skipped: N  |  Errors: N`

---

## Source tier precedence

From `Docs/corpus-generation-pipeline.md`:

| Tier | Sources | Role |
|------|---------|------|
| 1 — Primary | IHE TF, CH-EPR FHIR IG | Authoritative; SHALL/SHOULD/MAY |
| 2 — Secondary | ehealthsuisse "by example" | Examples; must not override tier 1 |
| 3 — Tertiary | Blogs, vendor docs | Optional; must be consistent with tier 1 |

---

## HITL checkpoints

| Stage | What to verify |
|-------|----------------|
| H1 | Manifest fields, URLs, few-shot file |
| H2 | H1 title, 4–8 H2, metadata annotations |
| H2c | Client implementation consistency |
| H3 | Normative alignment with tier 1 |
| H4 | Smoke test via ingestion + search |
