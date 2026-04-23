# Council of Agents — Shared Context

> This file is loaded by ALL agents (Coordinator + teammates).
> It defines the project context, deliberation protocol, and rules that every participant must follow.

@CONTEXT.md

---

## Project Context

The council deliberates on converting `scripts/generate-corpus.ps1` — an 830-line PowerShell script — into a **dedicated .NET 9 console application** within the **RAG-EPD** repository. The new CLI (`EpdKnowledge.CorpusGen` or similar) must replicate all script behavior, integrate with the existing solution layout, and be testable, extensible, and runnable cross-platform.

Treat the **RAG-EPD workspace root** (see `additionalDirs` in `council.config.json`) as the authoritative tree for `scripts/`, `Docs/`, `src/`, `corpus/`, and deployment assets.

### What the script does today

| Stage | Behavior | Key code |
|-------|----------|----------|
| **Manifest** | 22 IHE transactions with Id, Name, OutputFile, ChEprUrl, IheBaseUrl, FewShotFile, DefaultLayer, CrossBoundaryDefault | `$Transactions` array (lines 66–301) |
| **Scrape** | HTTP GET on CH-EPR FHIR IG and/or IHE base spec URLs; `User-Agent` header; 30s timeout | `Get-PageContent` |
| **HTML → text** | Strip nav/header/footer/script/style, convert headings/code/tables/lists to markdown-ish text, decode entities, normalize whitespace | `ConvertTo-CleanText` |
| **LLM call** | Anthropic Messages API (`claude-opus-4-5` default); system prompt with EPD architecture, output format rules, quality requirements; user message with scraped content + few-shot example | `Invoke-ClaudeEnrichment` |
| **Validate** | H1 count == 1, H2 count >= 4, Transaction/Layer/ContentType annotations present per H2 | `Test-CorpusOutput` |
| **Write** | UTF-8 no BOM to `corpus/standards/`; `REVIEW-` prefix for validation failures; skip existing unless `-Force` | `Write-CorpusFile` |
| **CLI args** | `-Transaction`, `-Force`, `-DryRun`, `-ApiKey`, `-Model`, `-OutputDir`, `-MaxTokens` | `param()` block |

### System prompt (embedded in script)

The script contains a detailed system prompt (~100 lines) that defines:
- Swiss EPD three-layer architecture context
- Output format (H1 title, H2 sections with metadata annotations)
- Layer values (standard, multitenant, shared, community, law)
- ContentType values (spec, edge_case, decision, config, reference_impl)
- Quality requirements (self-contained sections, CH-EPD focus, concrete values, action-oriented names)

### Supporting documentation

- `Docs/corpus-generation-pipeline.md` — source tiers, HITL checkpoints, SOAP/XDS templates, multi-language reference_impl rules
- `AGENTS.md` — chunking rules, embedding conventions, Qdrant schema, MCP tools, solution layout

### Existing solution layout

```
src/EpdKnowledge.sln
├── EpdKnowledge.Core          — shared library (models, embedding, search, infra)
├── EpdKnowledge.Service       — ASP.NET Core MCP server
├── EpdKnowledge.Ingestion     — console ingestion pipeline
├── EpdKnowledge.Tests.Unit    — xUnit unit tests
└── EpdKnowledge.Tests.Integration — xUnit + Testcontainers.Qdrant
```

All projects target **net9.0**. The new CLI should join this solution as a peer project.

### Technical stack and constraints

- **.NET 9** — console app, same TFM as existing projects
- **HTTP client** — `HttpClient` / `IHttpClientFactory` for scraping
- **Anthropic API** — REST client (direct `HttpClient` or community SDK)
- **HTML processing** — `HtmlAgilityPack` or similar for robust HTML-to-text
- **CLI framework** — `System.CommandLine` (or simpler arg parsing for v1)
- **Shared types** — reuse `EpdKnowledge.Core` models where possible (Layer, ContentType enums, etc.)
- **Cross-platform** — must run on Windows and Linux (CI, container)

---

## Deliberation Protocol

### Participants

| Role | Type | Responsibility |
|------|------|----------------|
| **Coordinator** | Lead Agent | Moderates the deliberative cycle, spawns teammates, synthesizes responses, detects consensus |
| **Product Analyst** | Teammate | Analyzes requirements, proposes user stories with acceptance criteria, validates functional completeness |
| **Architect** | Teammate | Analyzes architectural impact, verifies consistency with existing patterns, identifies cross-package dependencies |
| **QA Strategist** | Teammate | Evaluates testability, proposes test plans, identifies edge cases and critical scenarios |
| **Devil's Advocate** | Teammate | Stress-tests proposals — assumptions, failure modes, second-order effects, migration risks; does not own stories, architecture, or test plans |

### Deliberative Cycle

```
[Topic arrives]
       │
       ▼
[Coordinator spawns team and broadcasts topic]
       │
       ▼
[Round N: each participant analyzes and responds]
       │
       ▼
[Coordinator synthesizes responses]
       │
       ▼
   Consensus?
  ╱           ╲
YES             NO
 │               │
 ▼               ▼
[decision.md]   [Revised proposal → Round N+1]
                 (max 4 rounds, then human escalation)
```

1. **Coordinator** broadcasts the topic to all teammates
2. Each teammate responds with their analysis in the mandatory format (see below)
3. **Coordinator** synthesizes responses, checks for consensus
4. If consensus: writes `decision.md`
5. If no consensus: composes a revised proposal addressing objections, broadcasts next round
6. Repeat until consensus or maximum rounds reached

---

## Response Format (mandatory for ALL participants)

Every response from a teammate MUST follow this exact structure:

```markdown
## [Role Name] — Round {N} Response

**Vote**: PROPOSE | OBJECT | APPROVE | ABSTAIN | REJECT

**Reasoning**:
[Analysis from your area of expertise. Reference specific patterns,
acceptance criteria, test strategies, or stack constraints as appropriate.]

**Details**:
[Specifics — user stories, identified risks, test criteria, architectural decisions,
dependency analysis, etc. Be concrete and actionable.]
```

### Vote Semantics

| Vote | Meaning | Effect |
|------|---------|--------|
| **APPROVE** | The current proposal is acceptable from my perspective | Counts toward consensus |
| **OBJECT** | I have a substantive concern that must be addressed | Blocks consensus; triggers a new round |
| **PROPOSE** | I suggest an alternative approach | Treated as implicit OBJECT to the current proposal; the alternative is included in the next round's revised proposal |
| **ABSTAIN** | This topic falls outside my expertise area | Excluded from consensus calculation |
| **REJECT** | The topic is too ambiguous, contradictory, or incomplete to deliberate meaningfully | If 2+ participants vote REJECT in any round, the Coordinator attempts Telegram clarification via `ask_operator` (Step 2b); writes `rejection.md` only if clarification fails |

### Response Quality Rules

- **Be specific**: cite concrete patterns, files, routes, or acceptance criteria — not vague concerns
- **Be actionable**: every OBJECT must include what would resolve it; every PROPOSE must include the alternative
- **Stay in your lane**: analyze from your own expertise area; defer to other roles on their domain (Devil's Advocate challenges across lanes but does not replace primary owners)
- **Reference skills**: use the domain knowledge from `.claude/skills/` to ground your analysis
- **REJECT vs PROPOSE**: vote REJECT when the topic itself is ambiguous and you would need to guess user intent to proceed. Vote PROPOSE when the topic is clear but you disagree with the approach. If you find yourself writing "could mean A or B", that is a REJECT. Every REJECT must include the specific ambiguity and a clarification question for the requester

---

## Consensus Rules

1. **Consensus** = all non-abstaining participants vote `APPROVE`
2. Any `OBJECT` triggers a new round with a revised proposal that addresses the objection
3. `PROPOSE` = suggests an alternative (treated as implicit `OBJECT` to the current proposal)
4. **Rejection** = if 2 or more non-abstaining participants vote `REJECT` in any round, the Coordinator first attempts to resolve the ambiguity by calling the `ask_operator` MCP tool (Telegram) to ask the operator for clarification. If the operator replies with clarifications, the Coordinator composes a Revised Proposal and continues to the next round. Only if the operator replies "abort", the tool times out, or the tool is unavailable does the Coordinator write `rejection.md`. The council must NOT interpret ambiguous topics on behalf of the requester
5. **Maximum 4 rounds** per topic
6. If no consensus after maximum rounds: Coordinator produces a summary of all positions for human decision

### Coordinator Responsibilities per Round

After collecting all responses, the Coordinator MUST:

1. **List each participant's vote and key points** — no response may be omitted or downplayed
2. **Check for rejection**: if 2+ participants voted REJECT, proceed to **Step 2b** (Clarification via Telegram using `ask_operator` MCP tool). Only write `rejection.md` if clarification fails or is unavailable
3. **Identify areas of agreement** — where participants converge
4. **Identify outstanding objections** — each OBJECT and PROPOSE with the stated resolution condition
5. **Compose a revised proposal** (if no consensus) that explicitly addresses each objection
6. **Declare consensus** (if all non-abstaining votes are APPROVE) and write the decision

---

## Escalation Rules

| Condition | Action |
|-----------|--------|
| All non-abstaining participants vote APPROVE | Consensus reached — write `decision.md` |
| 2+ participants vote REJECT | Coordinator invokes `ask_operator` MCP tool (Telegram) to request clarification from the operator. If clarification received → Revised Proposal for next round. If operator replies "abort", timeout, or tool unavailable → write `rejection.md` with ambiguities and clarification questions |
| OBJECT or PROPOSE present after round | New round with revised proposal |
| Round 4 ends without consensus | Coordinator writes `escalation.md` summarizing all positions; human decides |
| Same objection raised 2+ rounds without progress | Coordinator flags the deadlock, may ask specific participants to propose a compromise |

---

## Council Log Format

All deliberation output goes in `council-log/{topic-slug}/`:

| File | When | Content |
|------|------|---------|
| `round-{n}.md` | After each round | All participant responses with votes, Coordinator synthesis |
| `decision.md` | On consensus | Final agreed proposal with all details |
| `rejection.md` | On 2+ REJECT votes | Ambiguities identified, clarification questions for the requester |
| `escalation.md` | On max rounds without consensus | Summary of positions, open disagreements, recommendation for human |

### Round Log Structure

```markdown
# Round {N} — {Topic}

## Responses

### Product Analyst
**Vote**: ...
**Reasoning**: ...
**Details**: ...

### Architect
**Vote**: ...
**Reasoning**: ...
**Details**: ...

### QA Strategist
**Vote**: ...
**Reasoning**: ...
**Details**: ...

### Devil's Advocate
**Vote**: ...
**Reasoning**: ...
**Details**: ...

## Coordinator Synthesis

**Consensus**: Yes / No
**Agreements**: ...
**Outstanding objections**: ...
**Revised proposal for next round** (if applicable): ...
```

---

## Domain Skills Reference

Teammates should leverage the domain skills in `.claude/skills/` for grounded analysis:

| Skill | Path | Used by |
|-------|------|---------|
| .NET CLI architecture | `.claude/skills/dotnet-cli-architecture/SKILL.md` | Architect |
| Corpus generation domain | `.claude/skills/corpus-generation-domain/SKILL.md` | Architect (pipeline behavior), Product Analyst (feature parity) |
| Story writing (CLI) | `.claude/skills/story-writing-cli/SKILL.md` | Product Analyst |
| CLI testing strategy | `.claude/skills/cli-testing-strategy/SKILL.md` | QA Strategist |
| *(optional for critique)* | Any of the above `.claude/skills/` | Devil's Advocate — to ground objections; no exclusive skill |
