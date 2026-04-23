# Round 1 — Valutiamo come approcciarsi all'observability strutturata del Council Console

## Topic

"Valutiamo come approcciarsi all'observability strutturata del Council Console"

---

## Responses

### Product Analyst

**Vote**: PROPOSE

**Reasoning**:

The topic can be decomposed into **three independent observability stories**, each tied to a distinct stakeholder with different acceptance criteria. This framing resolves scope ambiguity:

1. **Deliberation Audit Trail** (Team Lead / Reviewer) — decision traceability
2. **Operational Health Metrics** (Platform Engineer) — agent/engine health monitoring
3. **MCP Tool Observability** (EPD Developer) — RAG context and tool performance during deliberation

**Details**:

- **Story 1: Audit Trail** — Each round logged with timestamp, participant, vote, reasoning hash (encrypted). Stored in `council-log/{topic-slug}/`, version-controlled, access-audited. Success: Team Lead validates decision in < 2 minutes.

- **Story 2: Health Metrics** — Prometheus metrics: round duration, consensus time, agents spawned, agent response latency, MCP tool calls. Cardinality safeguards (no topic slugs as labels). Alerting rules for hung councils. Success: detect unresponsive agents within 5 seconds.

- **Story 3: MCP Observability** — Structured JSON logs per tool call: tool_name, input_query, latency_ms, result_count, embedding_model, reranker_score. Correlated with decision_id and participant. Queryable API. 30-day retention. Success: Developer correlates poor decision to missing RAG results in < 5 minutes.

---

### Architect

**Vote**: OBJECT

**Reasoning**:

Topic is too ambiguous to architect. System has three distinct layers (Coordinator, Teammates, Synthesis), each with different observability needs. Five key ambiguities block architecture:

1. **Scope**: Framework only? Framework + MCP calls? Framework + UI? Framework + ingestion?
2. **Distributed tracing**: Should correlation IDs propagate across HTTP → agent processes → decision writes?
3. **Metrics definition**: Latency? Throughput? Quality? Resource usage?
4. **Log aggregation target**: Centralized (App Insights, ELK)? Cloud-managed? Local?
5. **Audit vs. operational**: Enhance Run._lines model, replace it, or parallel?

**Details**:

Current baseline: EpdKnowledge.Service has health probes + ILogger, no tracing. Council Console Server has JSON console logging, per-run event channels, agent subprocess capture. Kubernetes has HTTP probes only, no metrics exporter.

Architectural constraints: Coordinator spawns agents as subprocesses (breaks automatic tracing); Run._lines is in-memory buffer; MCP tools return business data (log metadata only); no K8s sidecar/admission controller.

Requester must clarify primary use case (debugging vs. monitoring vs. audit), integration target (K8s-native vs. cloud vs. OSS), and minimum viable observability.

---

### QA Strategist

**Vote**: OBJECT

**Reasoning**:

Cannot write testable criteria without scope clarity. Three critical gaps:

1. **Acceptance Criteria Undefined**: Without knowing if observing (a) deliberation latency, (b) MCP overhead, (c) agent compliance, or (d) all, cannot define "passing." Each requires different test harnesses.

2. **Observability Itself Untested**: How verify observability data is accurate? Needs deterministic scenarios with known metrics, cross-validation between sources, observer effect tests.

3. **Risk-Based Tests Missing**: Devil's Advocate's concerns (observer effect, data sensitivity, alert fatigue) should become test cases, not left implicit.

**Details**:

Before consensus, clarify: (1) Primary stakeholder (Platform Engineer, Team Lead, Developer, Curator)? (2) What "structured" means (JSON? Prometheus? OpenTelemetry? Audit logs?)? (3) Observable signals with concrete success criteria (e.g., "latency ±5% vs. wall-clock")? (4) Edge cases (timeout detection, concurrent councils, collector failure, PII scrubbing)?

---

### Devil's Advocate

**Vote**: OBJECT

**Reasoning**:

Topic is sound, but **six grave residual risks** must be mitigated in design before consensus:

**Details**:

1. **Observer Effect Corrupts Deliberation** — Agents alter behavior when observed; teams rush or over-document. *Resolve*: A/B test two councils (with/without observability); measure deliberation time + decision quality. Only proceed if no measurable difference.

2. **Observability Data Is Liability** — Council discusses EPD boundaries, security decisions, ADRs; logs expose patterns. If logs leak, discoverable liability emerges. *Resolve*: Define data governance (safe fields: timestamps/counts; unsafe: topic text/reasoning); retention (delete after N days or aggregate only); access control (who sees what); incident response.

3. **Operator Alert Fatigue** — Without explicit decision triggers, dashboard is noise. Operator ignores signals. *Resolve*: Define precise rules ("Alert if consensus not reached by round 2 AND all votes same type"; "Log outcomes only, not reasoning").

4. **Operator Authority vs. Team Autonomy** — Temptation to use observability for micromanagement. *Resolve*: Operator can view/trigger review, but cannot modify/cancel rounds. Observability informs judgment, doesn't drive auto-responses.

5. **Retention Creates Governance Risk** — Historical observability reveals voting patterns, personnel decisions could be influenced. *Resolve*: Logs deleted after N days (no long-term analysis); if longer retention needed, store aggregates only, not reasoning.

6. **"Structured" Choice Drives Implementation** — JSON vs. Prometheus vs. OpenTelemetry is business decision, not technical. *Resolve*: Clarification must specify signal types (metrics only / metrics+logs / full tracing).

Until these risks are explicitly addressed in design, I OBJECT to proceeding.

---

## Coordinator Synthesis

**Consensus**: NO (1 PROPOSE, 3 OBJECT)

**Vote Summary**:
- Product Analyst: PROPOSE with three-story decomposition
- Architect: OBJECT — five ambiguities blocking architecture
- QA Strategist: OBJECT — three testability gaps
- Devil's Advocate: OBJECT — six residual risks needing design mitigation

**Agreements**:

1. **Observability is needed** — all participants acknowledge Council Console needs visibility
2. **Three-story decomposition is sound** — Architect/QA implicitly endorse by asking "which stakeholder is primary?" (suggesting breakdown is valid)
3. **Data governance and risks matter** — all three objecting parties emphasize sensitivity and unintended consequences
4. **Stakeholder prioritization is key** — all ask "who benefits?" and "which story first?"

**Outstanding Objections**:

- **Architect**: Five ambiguities (scope, tracing, metrics type, aggregation target, audit vs. operational)
- **QA Strategist**: Testability gaps (which stakeholder, what "structured" means, success criteria, risk test cases)
- **Devil's Advocate**: Six risks (observer effect, data liability, alert fatigue, authority, retention, signal choice)

**All resolve with operator clarification of:**
1. Primary stakeholder (which story: Audit / Health / MCP?)
2. Core pain point (performance, trust, reliability, compliance, or operations?)
3. Signal types (JSON logs / Prometheus metrics / OpenTelemetry traces / all?)
4. Design commitment to risk mitigation (A/B test, data governance, operator boundaries, retention policy)

**Next Step**: Attempt Telegram clarification via `ask_operator`. If timeout/abort, write findings.md.

