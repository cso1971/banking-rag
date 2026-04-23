---
name: Story Writing (CLI Conversion)
description: User story format, INVEST principles, and acceptance criteria patterns for CLI tool development and script-to-.NET conversion projects.
used_by: Product Analyst
---

# Story Writing (CLI Conversion) — Skill

This skill provides structured guidance for writing user stories and acceptance criteria when converting a PowerShell script into a .NET CLI application. Stories must be specific to the corpus generation pipeline domain and reference concrete CLI behavior.

---

## Story format

Every user story must follow this template:

```
As a [Knowledge Curator | EPD Developer | Platform Engineer | Team Lead / Reviewer],
I want [specific CLI capability],
so that [measurable benefit].
```

### Domain roles

| Role | Primary concerns |
|------|-----------------|
| **Knowledge Curator** | Running the CLI, managing transactions, reviewing output quality, dry-run previews |
| **EPD Developer** | Consuming high-quality corpus via RAG; consistent chunking; correct metadata |
| **Platform Engineer** | Exit codes for CI, structured logging, env var configuration, containerization |
| **Team Lead / Reviewer** | HITL review, REVIEW- prefix files, validation messages, traceability |

Never use generic "user" or "admin".

---

## INVEST principles for CLI stories

| Principle | How to apply |
|-----------|-------------|
| **Independent** | Each pipeline stage (scraping, conversion, LLM, validation, writing) can be a separate story |
| **Negotiable** | The implementation approach is the Architect's domain; stories specify WHAT, not HOW |
| **Valuable** | Every story must deliver runnable value — a CLI that does at least one useful thing end-to-end |
| **Estimable** | Scope is concrete: "scrape one URL and convert to text" vs "handle all edge cases" |
| **Small** | Break large stories (e.g. "full pipeline") into stages; each deliverable in a sprint increment |
| **Testable** | Every AC has a pass/fail assertion: exit code, file content, console output pattern |

---

## Acceptance criteria patterns

### CLI argument behavior

```
Given the CLI is invoked with --transaction ITI-65
When the pipeline runs
Then only the ITI-65 entry from the manifest is processed
And the exit code is 0 if successful
```

```
Given no --api-key argument and ANTHROPIC_API_KEY env var is not set
When the CLI starts
Then it prints an error message mentioning the missing API key
And exits with code 2
```

### Scraping behavior

```
Given the manifest entry for ITI-71 has ChEprUrl = "https://fhir.ch/ig/ch-epr-fhir/iti-71.html"
When the scraper fetches the URL
Then it sends HTTP GET with User-Agent "EPD-CorpusGen/1.0" (or similar)
And timeout is 30 seconds
And the raw HTML is returned
```

```
Given the URL returns HTTP 404
When the scraper processes it
Then it logs a warning (not an error)
And returns empty content
And the pipeline continues to the next source or falls back to model knowledge
```

### LLM enrichment behavior

```
Given scraped content and a few-shot example
When Claude is called
Then the request includes the system prompt, model name, and max_tokens
And the user message contains the scraped content with source labels
And the few-shot example is included
```

```
Given Claude returns a response wrapped in ```markdown fences
When the response is processed
Then the fences are stripped before validation
```

### Validation behavior

```
Given generated content with 1 H1 and 6 H2 sections, each with Transaction/Layer/ContentType
When validation runs
Then the result is PASS
```

```
Given generated content with 0 H1 or fewer than 4 H2 sections
When validation runs
Then the result is FAIL with specific messages
And the output file gets the REVIEW- prefix
```

### File output behavior

```
Given --dry-run is specified
When the pipeline completes enrichment
Then the generated content is printed to console
And no files are written to disk
And the exit code is 0
```

```
Given the output file already exists and --force is NOT specified
When the pipeline reaches the write stage
Then the transaction is skipped
And the skip is counted in the summary
```

```
Given content that passes validation
When written to disk
Then the file is UTF-8 encoded without BOM
And the directory is created if it doesn't exist
```

### Summary and exit behavior

```
Given 22 transactions processed with 18 written, 3 skipped, 1 error
When the pipeline completes
Then the summary line shows "Written: 18 | Skipped: 3 | Errors: 1"
And the exit code is 1 (partial success)
```

---

## Story decomposition for script conversion

### Recommended epic structure

| Epic | Stories | Priority |
|------|---------|----------|
| **E1: CLI skeleton** | Project setup, arg parsing, exit codes, help text | P1 |
| **E2: Transaction manifest** | Manifest model, loading, filtering by ID, validation | P1 |
| **E3: HTTP scraping** | Page scraper, timeout, User-Agent, error handling | P1 |
| **E4: HTML-to-text** | HTML converter, heading/code/table/list handling, entity decode | P1 |
| **E5: LLM integration** | Anthropic client, system prompt, user message assembly, response parsing | P1 |
| **E6: Output validation** | Validator service, H1/H2/metadata checks, structured results | P1 |
| **E7: File output** | Writer service, UTF-8 no BOM, force/skip/dry-run, REVIEW- prefix | P1 |
| **E8: Pipeline orchestration** | Per-transaction loop, error isolation, aggregate summary | P1 |
| **E9: Improvements** | Structured logging, parallel scraping, retry policies, JSON manifest | P2 |

### Story ordering

1. **CLI skeleton + manifest** — runnable CLI that lists transactions (proves arg parsing and manifest work)
2. **Scraping + HTML conversion** — fetch and convert a single URL (proves HTTP and text processing)
3. **LLM integration** — call Claude for one transaction (proves API integration)
4. **Validation + file output** — validate and write one file (proves end-to-end)
5. **Pipeline orchestration** — loop all transactions with error handling (feature parity)
6. **Improvements** — optional enhancements beyond parity

---

## Feature parity checklist

When reviewing story completeness, verify coverage for:

- [ ] All 7 CLI arguments mapped with correct defaults
- [ ] Transaction manifest with all 22 entries and all fields
- [ ] Filtering by transaction ID (single or all)
- [ ] HTTP scraping with timeout and User-Agent
- [ ] HTML-to-text conversion preserving headings, code, tables, lists
- [ ] Anthropic API call with correct headers, body shape, and timeout
- [ ] System prompt included verbatim (or verifiably equivalent)
- [ ] Few-shot example loading from output directory
- [ ] Content assembly with source labels
- [ ] Output validation (H1, H2, metadata annotations)
- [ ] File writing (UTF-8 no BOM, directory creation, REVIEW- prefix)
- [ ] Skip existing files without --force
- [ ] Dry-run mode (console preview, no files written)
- [ ] Progress reporting per transaction
- [ ] Summary line (written/skipped/errors)
- [ ] Exit codes (0 = success, 1 = partial, 2 = fatal)
- [ ] Error isolation (one transaction failure doesn't stop the batch)
