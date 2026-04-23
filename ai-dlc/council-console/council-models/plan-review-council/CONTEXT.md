@CONTEXT.md

# Plan Review Council — Focal Anchor

## Purpose

This council reviews implementation plans for the RAG-EPD project from four perspectives (architecture, product, development, stakeholders) and produces actionable user stories with tasks that are understandable to both developers and non-technical stakeholders.

## Layout


| Path                                             | Role                                                      |
| ------------------------------------------------ | --------------------------------------------------------- |
| `council.config.json`                            | Council configuration (3 rounds, 6 agents)                |
| `agents/coordinator.md`                          | Moderates deliberation, synthesizes consensus             |
| `agents/user-story-writer.md`                    | Observes deliberation, creates Azure DevOps work items    |
| `agents/product-owner.md`                        | Decomposes into user stories with acceptance criteria     |
| `agents/dev-lead.md`                             | Assesses feasibility, effort, execution order             |
| `agents/stakeholder-proxy.md`                    | Translates for non-technical audience, defines milestones |
| `agents/devils-advocate.md`                      | Challenges assumptions, exposes hidden costs, proposes simpler alternatives |
| `.claude/skills/epd-evaluation-context/SKILL.md` | Domain knowledge about RAG-EPD evaluation framework       |
| `council-log/`                                   | Output directory for deliberation results                 |


## Topic Path Format

The topic should be a **relative path** from the `council-console/` root to a folder or file containing:

- An implementation plan (markdown with tasks and steps)
- Optionally, the design spec that generated the plan

Example: `../../Docs/KarpathyLoop/`

## Quick Reference


| Aspect     | This Council                                                 | vs. Hub-and-Spoke Console                       | vs. Story Refinement Pipeline                        |
| ---------- | ------------------------------------------------------------ | ----------------------------------------------- | ---------------------------------------------------- |
| **Goal**   | Review plan, produce stories + tasks                         | Evaluate feature proposals for Council Console  | Refine deliberation output into implementation specs |
| **Input**  | Implementation plan + design spec                            | Feature topic (free text)                       | Deliberation decision.md                             |
| **Output** | decision.md with user stories, task breakdown, milestone map | decision.md with approved/rejected proposal     | Refined stories + decomposed tasks                   |
| **Agents** | USW, PO, Dev Lead, Stakeholder Proxy, Devil's Advocate       | UX Analyst, Backend Strategist, DevOps Guardian | Story Analyst, Code Archaeologist, Acceptance Gate   |
| **Rounds** | 3                                                            | 4                                               | 2 per stage                                          |


