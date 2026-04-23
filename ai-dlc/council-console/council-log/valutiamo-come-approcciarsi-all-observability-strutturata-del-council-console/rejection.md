# Rejection — Valutiamo come approcciarsi all'observability strutturata del Council Console

**Round**: 1
**Outcome**: Topic rejected — insufficient clarity for deliberation
**REJECT votes**: 3 participants (Product Analyst, Architect, QA Strategist)
**Objection votes**: 1 (Devil's Advocate — substantive concerns, not topic ambiguity)

---

## Ambiguities Identified

### 1. Stakeholder and Primary Beneficiary (Critical)

**Ambiguity**: The topic does not specify who benefits from structured observability of the Council Console. 

**Why it matters**: Different stakeholders have completely different observability needs. An EPD Developer debugging a failed council decision needs tracing; a Platform Engineer needs infrastructure metrics; a Team Lead needs audit trails; a Knowledge Curator needs corpus-ingestion-related decision metrics. Each would drive different architecture, data collection, and operator UI.

**REJECT voters**: Product Analyst, QA Strategist cite this as primary ambiguity.

---

### 2. "Council Console" Scope is Overloaded

**Ambiguity**: "Council Console" could refer to:
- **(a)** The deliberation framework itself — agent spawning, round orchestration, voting logic, consensus detection, decision file writes
- **(b)** The UI layer — web dashboard (`http://localhost:8002`), CLI output, log rendering
- **(c)** The EPD Knowledge RAG integration — MCP tool calls, embedding/reranking latency, Qdrant queries made *during* deliberation
- **(d)** All of the above

**Why it matters**: Observability for a distributed deliberation engine (tracing agent response latencies, detecting hung agents) is architecturally different from observability for a web dashboard (render latency, state sync) or observability of embedded RAG queries (vector search quality, MCP contract violations). They require different instrumentation, different backends (logs, metrics, traces), and different operator interfaces.

**REJECT voters**: Architect, QA Strategist identify this as blocking — cannot assign technical work without clarity on scope.

---

### 3. "Structured Observability" is Undefined

**Ambiguity**: The term "structured" could mean:
- **Structured logging**: JSON logs with fixed schema, machine-parseable
- **Metrics**: Prometheus-style counters/gauges (round latency, consensus count, rejection count)
- **Distributed tracing**: OpenTelemetry spans linking coordinator → agents → MCP calls → Qdrant/ONNX
- **Audit trails**: Full decision lineage with timestamps, versions, participant votes, approval chains
- **Any combination of the above**

**Why it matters**: Each approach has vastly different overhead (storage, compute), operator burden (dashboards vs logs vs alerts), and governance (who sees what). A choice among these drives implementation strategy and cost.

**REJECT voters**: QA Strategist, Architect both cite this — cannot write acceptance criteria without knowing signal types.

---

### 4. Scope Boundary — What is "In" and "Out" of Observability

**Ambiguity**: Should observability cover:
- **Only the Council deliberation cycle**: topic received → rounds executed → decision/rejection/escalation file written?
- **Also MCP tool integration**: when deliberation calls RAG tools (SearchInternalKnowledge, GetTransactionContext, VerifyBoundaryCompliance), log those calls and latencies?
- **Also downstream consumption**: observe what Claude Code agents do with the decision?
- **Also ingestion pipeline**: observe corpus indexing decisions made by councils?

**Why it matters**: Each boundary choice affects which projects and services are instrumented (Council Console only vs Console + Service + Ingestion), data storage requirements, and cross-team coordination.

**REJECT voters**: Product Analyst cites this; Architect names it as blocking.

---

### 5. Core Problem/Pain Point (Critical)

**Ambiguity**: The topic does not state what problem observability is solving.

**Why it matters**: Without a stated pain point, the council cannot evaluate whether the proposed solution is proportionate. Is this about:
- **Performance debugging**: "A council took 30 minutes to reach consensus; I don't know why"?
- **Trust and transparency**: "I don't trust decisions because I can't see the full deliberation trail"?
- **Reliability**: "Agents are failing silently and I have no way to detect it"?
- **Compliance and audit**: "I need a legally defensible record of how a decision was reached"?
- **Operational health**: "I have no visibility into whether councils are healthy"?

Each pain point drives different observability design.

**REJECT voters**: Product Analyst and QA Strategist both emphasize this.

---

## Clarification Questions

**Required before the council can reconvene:**

1. **Who is the primary stakeholder?**
   - EPD Developer (using Council output in Claude Code)?
   - Platform Engineer (operating Council in AKS or local dev)?
   - Team Lead / Reviewer (validating decision quality)?
   - Knowledge Curator (tracking corpus-related decisions)?
   - **Please choose one primary stakeholder, or define their ordering if multiple.**

2. **What is the core problem observability solves?**
   - Performance/latency debugging?
   - Trust and transparency in decisions?
   - Reliability and failure detection?
   - Compliance and audit trails?
   - Operational health monitoring?
   - **Please state the problem in 1–2 sentences.**

3. **What "Council Console" systems need observability?**
   - The deliberation engine (agent spawning, rounds, voting, synthesis)?
   - The Console UI/CLI (dashboard rendering, log display)?
   - The MCP tool integration (RAG service calls made during deliberation)?
   - All of the above?
   - **Please be specific about scope.**

4. **What does "structured observability" mean in your context?**
   - Structured logs (JSON format with fixed schema)?
   - Metrics (Prometheus-style counters/gauges)?
   - Distributed traces (OpenTelemetry)?
   - Audit logs (decision lineage with timestamps and approvals)?
   - **Please list which types of signals you need.**

5. **What is the observability scope boundary?**
   - Only the Council deliberation cycle (topic in → decision/rejection/escalation out)?
   - Also MCP tool calls made during deliberation?
   - Also downstream — how decisions are consumed by agents?
   - **Please define what is in scope.**

---

## Recommendation

**For the requester to proceed:**

1. **Answer at least 3 of the 5 clarification questions above.** A single paragraph per question is sufficient.
2. **Rephrase the original topic** with the answers integrated. Example:

   > "Structured observability of the Council Console for Platform Engineers: we need Prometheus metrics + JSON logs to monitor deliberation engine health (agent latency, consensus time, round count) so that AKS operators can detect hung councils and alert the team."

3. **Once clarified, the council will reconvene for Round 2** with a revised proposal that all participants can analyze meaningfully.

---

## Why This Matters

The council's duty is to reach sound decisions through deliberation. Voting REJECT on an ambiguous topic is not obstructionism — it is a safeguard against designing a solution to an unclear problem. Proceeding without clarity risks:

- Building observability that the real stakeholders don't need
- Instrumenting the wrong systems with the wrong signals
- Creating operator burden (dashboards, alerts) that aren't actionable
- Exposing sensitive deliberation patterns without consent or governance

**The council stands ready to deliberate once the topic is clarified.**

