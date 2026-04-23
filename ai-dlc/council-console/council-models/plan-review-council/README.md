# Plan Review Council

A deliberative council that reviews implementation plans from four expert perspectives and produces user stories, task breakdowns, and milestone maps.

## Agents

| Agent | Role | Focus |
|-------|------|-------|
| Coordinator | Moderator | Synthesizes consensus, writes decision, triggers USW |
| User Story Writer | Backlog engineer | Observes deliberation, creates Azure DevOps work items |
| Product Owner | Value decomposition | User stories, acceptance criteria, MVP |
| Dev Lead | Feasibility | Effort, execution order, parallelism |
| Stakeholder Proxy | Communication | Milestones, plain language, progress visibility |
| Devil's Advocate | Skeptic | Challenge assumptions, hidden costs, simpler alternatives |

## How to Run

**Topic**: Relative path from `council-console/` to the folder containing the plan.

Example:
```
../../Docs/KarpathyLoop/
```

This folder should contain:
- `evaluation-framework-design.md` — design spec
- `implementation-plan.md` — implementation plan
- `expected-coverage.yaml` — domain coverage config

## Output

On consensus: `council-log/{topic-slug}/decision.md` containing:
- Executive summary (plain language)
- User stories with acceptance criteria
- Task breakdown with effort estimates
- Milestone map for stakeholders
- Risks and mitigations
- Scope decisions (what was cut by Devil's Advocate)
- Azure DevOps work item creation report (IDs, links)

Additionally: `azure-devops-report.md` with full work item inventory.

## Prerequisites

- `@azure-devops/mcp` — installed via npx (automatic)
- Azure DevOps org: `csolimandotnet` (hardcoded in `.mcp.json`)
- Azure DevOps project: `RAG-Swiss EPD Knowledge Base` (hardcoded in USW agent)
- Browser available for Microsoft login on first MCP tool call

## additionalDirs

`additionalDirs: ["../../../../"]` resolves to the RAG-EPD repository root, giving agents access to:
- `src/` — source code
- `tests/` — test infrastructure
- `corpus/` — knowledge base content
- `CLAUDE.md` — project conventions
