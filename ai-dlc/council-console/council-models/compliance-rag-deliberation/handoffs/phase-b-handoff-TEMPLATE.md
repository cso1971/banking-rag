# Phase A-B Handoff — {{TOPIC}}

<!--
  This is the AUTHORITATIVE TEMPLATE for the Session 1 → Session 2 handoff of
  the compliance-rag-deliberation council.

  WHO WRITES THIS FILE: the `coordinator-frame-propose` agent (Session 1),
  after completing Phase A (Round 1) and Phase B (Round 2) of the
  "Layered Deliberation with Lens Pass" protocol.

  WHO READS THIS FILE: the `coordinator-cross-converge` agent (Session 2), in
  its mandatory Step 0 before spawning any teammate.

  PURPOSE:
    - Carry Phase A + Phase B state forward without re-loading the full
      Session 1 transcript into Session 2's context.
    - Make the "Open Tensions for Phase C" explicit so Session 2 has a
      concrete starting agenda.
    - Give the operator a ready-to-paste kickoff for Session 2.

  OUTPUT LOCATION: `council-log/{{SESSION_1_TOPIC_SLUG}}/phase-b-handoff.md`

  HARD RULES FOR THE WRITER:
    - Do NOT simulate Phase C, Phase D, Lens Pass verdicts, or decision
      content. Everything in this file must be grounded in what teammates
      actually wrote in `round-1.md` and `round-2.md` of Session 1.
    - Every per-lane subsection MUST include a back-reference to the exact
      heading in `round-2.md` where the full proposal lives, so Session 2
      teammates can Read the original when the summary is insufficient.
    - Placeholders in this template use double braces (`{{...}}`) and must
      all be replaced with real content (or explicitly marked `TBD` with one
      line explaining why) before the file is considered valid.
-->

## 1. Metadata

- **Council model**: `compliance-rag-deliberation`
- **Session**: 1 of 2 (frame-propose)
- **Session 1 topic slug**: `{{SESSION_1_TOPIC_SLUG}}`
- **Session 1 log folder**: `council-log/{{SESSION_1_TOPIC_SLUG}}/`
- **Generated at**: `{{ISO_TIMESTAMP}}`
- **Coordinator prompt**: `agents/coordinator-frame-propose.md`
- **Config used**: `council.config.frame-propose.json`
- **Next phase**: C — Cross-examine (to be run in Session 2 with `council.config.cross-converge.json`)

### Participants and Phase B votes

| Role | Teammate name | Phase A vote | Phase B vote |
|------|---------------|--------------|--------------|
| Regulatory Domain Analyst | `{{RDA_NAME}}` | `{{RDA_VOTE_A}}` | `{{RDA_VOTE_B}}` |
| Knowledge Architect | `{{KA_NAME}}` | `{{KA_VOTE_A}}` | `{{KA_VOTE_B}}` |
| Retrieval Engineer | `{{RE_NAME}}` | `{{RE_VOTE_A}}` | `{{RE_VOTE_B}}` |
| User-Profile Advocate | `{{UPA_NAME}}` | `{{UPA_VOTE_A}}` | `{{UPA_VOTE_B}}` |
| Compliance Risk Officer | `{{CRO_NAME}}` | `{{CRO_VOTE_A}}` | `{{CRO_VOTE_B}}` |

---

## 2. Topic (as received)

> {{TOPIC_VERBATIM}}

---

## 3. Phase A — Consolidated Frame

<!--
  Distilled from Round 1 (Phase A). Write what the council agreed the problem
  IS, not what it proposes to do about it (that's Phase B).
-->

### 3.1 In-scope questions

- {{IN_SCOPE_Q1}}
- {{IN_SCOPE_Q2}}
- {{IN_SCOPE_Q3}}

### 3.2 Out-of-scope

- {{OUT_OF_SCOPE_1}}
- {{OUT_OF_SCOPE_2}}

### 3.3 Shared unknowns

- {{UNKNOWN_1}}
- {{UNKNOWN_2}}

### 3.4 Failure modes identified in Phase A

<!--
  These are the failure modes that agents (especially the Compliance Risk
  Officer, which has cross-lane privilege in Phase A) flagged as concerns.
  They are NOT yet mitigations — mitigations are Phase B proposals or later.
-->

- `{{FM-01}}` — {{FM_01_DESCRIPTION}}
- `{{FM-02}}` — {{FM_02_DESCRIPTION}}
- ...

### 3.5 Back-reference

Full Phase A transcript: [`council-log/{{SESSION_1_TOPIC_SLUG}}/round-1.md`](../council-log/{{SESSION_1_TOPIC_SLUG}}/round-1.md).

---

## 4. Phase B — Lane Proposals (compact summary)

<!--
  One subsection per lane. Use a compact summary (a few bullets or a short
  paragraph per sub-proposal). DO NOT paste the full Phase B text here — that
  would defeat the purpose of the handoff. Instead, provide the exact heading
  in round-2.md where the full text lives.

  Session 2 teammates can and will Read the full text from round-2.md when
  they need verbatim detail (e.g. to quote in an OBJECT). Your job is to give
  them enough to orient quickly.
-->

### 4.1 Regulatory Domain Analyst

**Summary**:

- {{RDA_SUMMARY_BULLET_1}}
- {{RDA_SUMMARY_BULLET_2}}
- {{RDA_SUMMARY_BULLET_3}}

**Full text**: [`round-2.md`, heading `### Regulatory Domain Analyst (Phase B)`](../council-log/{{SESSION_1_TOPIC_SLUG}}/round-2.md#regulatory-domain-analyst-phase-b)

### 4.2 Knowledge Architect

**Summary**:

- {{KA_SUMMARY_BULLET_1}}
- {{KA_SUMMARY_BULLET_2}}

**Full text**: [`round-2.md`, heading `### Knowledge Architect (Phase B)`](../council-log/{{SESSION_1_TOPIC_SLUG}}/round-2.md#knowledge-architect-phase-b)

### 4.3 Retrieval Engineer

**Summary**:

- {{RE_SUMMARY_BULLET_1}}
- {{RE_SUMMARY_BULLET_2}}

**Full text**: [`round-2.md`, heading `### Retrieval Engineer (Phase B)`](../council-log/{{SESSION_1_TOPIC_SLUG}}/round-2.md#retrieval-engineer-phase-b)

### 4.4 User-Profile Advocate

**Summary**:

- {{UPA_SUMMARY_BULLET_1}}
- {{UPA_SUMMARY_BULLET_2}}

**Full text**: [`round-2.md`, heading `### User-Profile Advocate (Phase B)`](../council-log/{{SESSION_1_TOPIC_SLUG}}/round-2.md#user-profile-advocate-phase-b)

### 4.5 Compliance Risk Officer

**Summary**:

- {{CRO_SUMMARY_BULLET_1}}
- {{CRO_SUMMARY_BULLET_2}}

**Full text**: [`round-2.md`, heading `### Compliance Risk Officer (Phase B)`](../council-log/{{SESSION_1_TOPIC_SLUG}}/round-2.md#compliance-risk-officer-phase-b)

---

## 5. Tentative Cross-Lane Alignment Table

<!--
  Copy-paste of the alignment table you produced at the end of round-2.md.
  This is the Coordinator's best-effort mapping of where lanes reinforce
  each other and where they disagree. Mark it TENTATIVE — it is input to
  Phase C, not output of it.
-->

> **Tentative — to be validated in Phase C.**

| Tension | Tentative resolution (to be confirmed or rewritten in Phase C) |
|---------|----------------------------------------------------------------|
| {{TENSION_1}} | {{TENTATIVE_RESOLUTION_1}} |
| {{TENSION_2}} | {{TENTATIVE_RESOLUTION_2}} |
| {{TENSION_3}} | {{TENTATIVE_RESOLUTION_3}} |

---

## 6. Open Tensions for Phase C

<!--
  This is the AUTHORITATIVE input to Session 2. Every tension listed here
  MUST be addressed by at least one teammate in Phase C (as an OBJECT with
  resolution condition, or as an explicit APPROVE if the tension dissolves
  under scrutiny).

  Be concrete: who disagrees with whom, on what, and what resolution would
  look like.
-->

### 6.1 {{TENSION_1_TITLE}}

- **Between**: `{{LANE_A}}` and `{{LANE_B}}`
- **What's at issue**: {{DESCRIPTION}}
- **Why it matters for compliance / retrieval / profiles**: {{STAKES}}
- **What a resolution would look like**: {{RESOLUTION_SHAPE}}

### 6.2 {{TENSION_2_TITLE}}

- **Between**: `{{LANE_A}}` and `{{LANE_B}}`
- **What's at issue**: {{DESCRIPTION}}
- **Why it matters**: {{STAKES}}
- **What a resolution would look like**: {{RESOLUTION_SHAPE}}

<!-- Add more subsections as needed. Minimum: one tension per genuine
     disagreement observed in Phase B. If there is no disagreement, state
     that explicitly here: Phase C will still run but will confirm rather
     than resolve. -->

---

## 7. Agreements across all lanes (provisional)

<!--
  Points where Phase B proposals already reinforce each other. Session 2
  should preserve these unless Phase C surfaces a reason to reopen. They
  are "provisional" because they have not yet survived cross-examination.
-->

- {{AGREEMENT_1}}
- {{AGREEMENT_2}}
- {{AGREEMENT_3}}

---

## 8. Session 2 kickoff instructions (for the operator)

### 8.1 Council Console UI inputs

- **Config path**:

  ```
  council-models/compliance-rag-deliberation/council.config.cross-converge.json
  ```

- **Topic** (paste verbatim, including the `Resume from handoff:` preamble):

  ```
  Resume from handoff:
  council-models/compliance-rag-deliberation/council-log/{{SESSION_1_TOPIC_SLUG}}/phase-b-handoff.md

  Continue with Phase C (Cross-examine). Use the "Tentative Cross-Lane
  Alignment Table" and "Open Tensions for Phase C" in the handoff as the
  starting point. Run Phase C, Phase D, and the Lens Pass. If a PROFILE_GAP
  is raised in the Lens Pass, run the Gap Focus round; otherwise write
  decision.md.

  Original Session 1 topic for context: {{TOPIC_VERBATIM_SHORT}}
  ```

### 8.2 What Session 2 will produce

- `council-log/<session-2-slug>/round-1.md` — Phase C (Cross-examine).
- `council-log/<session-2-slug>/round-2.md` — Phase D (Converge) + Lens Pass appendix.
- `council-log/<session-2-slug>/round-3.md` — Phase E (Gap Focus), only if a PROFILE_GAP was raised.
- `council-log/<session-2-slug>/decision.md` — the design memo (the one analytical artefact of this council).

Session 2's log folder will be **different** from Session 1's (it will be derived from the Session 2 topic slug). The handoff file remains in Session 1's folder.

### 8.3 What to do if Session 2 aborts

If Session 2's Step 0 aborts with `escalation.md` saying the handoff is malformed, verify that this file still contains all sections 1-7 with real content (no un-replaced `{{...}}` placeholders) and that the file path in the topic matches where the file actually lives on disk.
