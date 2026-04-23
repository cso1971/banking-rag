@CONTEXT.md

# Plan Review Council — Shared Protocol

## Project Context

The **RAG-EPD** project is a domain-specific Retrieval-Augmented Generation system for the Swiss Electronic Patient Record (EPD). It uses ONNX embeddings (multilingual-e5-base), Qdrant vector search, cross-encoder reranking, and exposes MCP tools for developers, compliance officers, and project managers.

This council reviews **implementation plans** and produces:
1. Feedback from four expert perspectives
2. User stories with acceptance criteria
3. Task breakdown with effort estimates
4. Milestone map for stakeholder communication

## Deliberation Protocol

### Cycle Overview

```
Round 1: Each agent reviews the plan from their perspective
         Coordinator synthesizes feedback, identifies conflicts
Round 2: Agents refine based on synthesis, propose stories/tasks
         Coordinator assembles draft story map
Round 3: Final vote on story map completeness
         Coordinator writes decision.md
Post:    User Story Writer creates Azure DevOps work items via MCP
         Coordinator appends creation report to decision.md
```

### Participants

| Agent | Expertise | Focus |
|-------|-----------|-------|
| **Coordinator** | Facilitation, synthesis | Moderates, detects consensus, writes output, triggers USW |
| **User Story Writer** | Backlog engineering | Observes deliberation, creates Azure DevOps work items post-consensus |
| **Product Owner** | User value, prioritization | User stories, acceptance criteria, MVP scope |
| **Dev Lead** | Implementation, effort | Feasibility, task granularity, execution order |
| **Stakeholder Proxy** | Non-technical communication | Milestones, progress visibility, plain language |
| **Devil's Advocate** | Skepticism, simplification | Challenge assumptions, hidden costs, simpler alternatives |

## Response Format

**Every agent response MUST follow this exact format:**

```markdown
## {Role Name} — Round {N} Response

**Vote**: APPROVE | OBJECT | PROPOSE | ABSTAIN | REJECT

**Reasoning**:
[Analysis from this agent's expertise area — 2-5 paragraphs]

**Details**:
[Specific output: stories, tasks, risks, milestones, etc.]
```

### Vote Semantics

| Vote | Meaning | When to use |
|------|---------|-------------|
| **APPROVE** | Plan/stories are ready as proposed | No blocking concerns from this perspective |
| **OBJECT** | Specific issues must be addressed | Identifies fixable problems with concrete suggestions |
| **PROPOSE** | Alternative approach or restructuring | The current structure needs significant changes |
| **ABSTAIN** | Outside this agent's expertise | Rare — only when topic is entirely irrelevant to role |
| **REJECT** | Fundamental problems, cannot proceed | Plan has critical flaws (missing requirements, impossible scope, etc.) |

## Consensus Rules

- **Consensus reached**: All agents vote APPROVE (or APPROVE + ABSTAIN)
- **Revision needed**: Any OBJECT or PROPOSE — coordinator synthesizes and triggers next round
- **Rejection**: 2+ REJECT votes — coordinator writes `rejection.md` with specific concerns
- **Escalation**: Max rounds reached without consensus — coordinator writes `escalation.md`

## Council Log Format

The coordinator writes these files to `council-log/{{TOPIC_SLUG}}/`:

| File | When | Content |
|------|------|---------|
| `round-{n}.md` | After each round | All agent responses + coordinator synthesis |
| `decision.md` | On consensus | Final user stories, task breakdown, milestone map |
| `azure-devops-report.md` | After USW creates work items | Work item IDs, links, creation summary |
| `rejection.md` | On 2+ REJECT | Blocking concerns, required clarifications |
| `escalation.md` | On max rounds | Summary of unresolved positions |

### Decision.md Structure (on consensus)

```markdown
# Plan Review — Decision

## Executive Summary
[2-3 sentences: what was reviewed, key findings, overall assessment]

## User Stories

### US-{NN}: {Story Title}
**As a** {role}, **I want** {capability}, **So that** {benefit}

**Acceptance Criteria:**
- [ ] AC-US{NN}-01: {testable criterion with exact command}
- [ ] AC-US{NN}-02: {testable criterion}

**Priority**: {Must / Should / Could}
**Effort**: {S / M / L / XL}
**Dependencies**: {US-XX or None}

### US-{NN}: {Next Story}
...

## Task Breakdown

### US-{NN} Tasks
| # | Task | Files | Effort | Depends on |
|---|------|-------|--------|-----------|
| T-{NN}-01 | {description} | {file paths} | {S/M/L} | — |
| T-{NN}-02 | {description} | {file paths} | {S/M/L} | T-{NN}-01 |

## Milestone Map

| Milestone | Stories Included | Deliverable | Target |
|-----------|-----------------|-------------|--------|
| M1: {name} | US-01, US-02 | {what stakeholders can see/test} | {relative timing} |
| M2: {name} | US-03, US-04 | {what stakeholders can see/test} | {relative timing} |

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|-----------|
| {risk} | {H/M/L} | {specific action} |

## Architecture Notes
[Architect's key observations about dependencies, coupling, technical debt]

## Open Questions
[Any unresolved items that need stakeholder input]
```

## Domain Skills Reference

All agents should read the domain skill for RAG-EPD evaluation context:
`.claude/skills/epd-evaluation-context/SKILL.md`

## Context References

- Design spec: referenced via `{{TOPIC}}` path — look for `evaluation-framework-design.md`
- Implementation plan: referenced via `{{TOPIC}}` path — look for `implementation-plan.md`
- RAG-EPD codebase: accessible via `additionalDirs` — root at `../../../../`
- CLAUDE.md (project): `../../../../CLAUDE.md` for project conventions
