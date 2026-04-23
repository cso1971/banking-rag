# Skill: SourceTier Content Model

> Single source of truth for the 6-tier `SourceTier` enum used across all corpus generation workers and the orchestrator.

---

## The 6-Tier Model

Every H2 chunk in the corpus carries a `SourceTier` metadata value. The tiers form a **precedence hierarchy**: lower-numbered tiers are more authoritative and must never be contradicted by higher-numbered tiers.

| Tier | Enum value | Content scope | Example H2 headings |
|------|------------|---------------|---------------------|
| **1** | `IheBase` | Pure IHE Technical Framework and FHIR core specifications | Overview, Message Structure, ATNA Audit Requirements, Error Handling |
| **2** | `ChEpd` | Swiss EPD national extensions, CH-EPR IG constraints, legal references | Swiss EPD Constraints, Authorization (CH-EPD Roles), Deprecation Workflow in CH-EPD |
| **3** | `Authoritative` | Other authoritative sources — eHealthSuisse guides, community docs, vendor documentation | Implementation Notes, Community Deployment Guidance |
| **4** | `ImplShared` | Language-agnostic implementation material — SOAP envelopes, XML templates, reusable patterns | SOAP Envelope Reference, SOAP Request Example, SOAP Namespaces |
| **5** | `ImplCsharp` | C# client implementation patterns | C# Resource Builder, C# Client Implementation, C# Response Handling, C# Configuration |
| **6** | `ImplKotlin` | Kotlin client implementation patterns | Kotlin Resource Builder, Kotlin Client Implementation, Kotlin Response Handling, Kotlin Configuration |

---

## C# Enum Definition (never rename)

```csharp
// src/EpdKnowledge.Core/Models/Enums.cs
enum SourceTier { IheBase, ChEpd, Authoritative, ImplShared, ImplCsharp, ImplKotlin }
```

These values are serialised into Qdrant payloads as `source_tier` (snake_case string). Renaming breaks existing indexed data.

---

## H2 Ordering Convention

Within each corpus file, H2 sections MUST follow tier order top-to-bottom:

```
# Transaction Title

## Overview                          ← IheBase (tier 1)
## Message Structure                 ← IheBase (tier 1)
## Actor Requirements                ← IheBase (tier 1)
## Swiss EPD Constraints             ← ChEpd (tier 2)
## Authorization (CH-EPD Roles)      ← ChEpd (tier 2)
## Error Handling                    ← IheBase (tier 1, edge_case)
## Implementation Notes              ← Authoritative (tier 3)
## SOAP Envelope Reference           ← ImplShared (tier 4)
## C# Resource Builder               ← ImplCsharp (tier 5)
## C# Client Implementation          ← ImplCsharp (tier 5)
## C# Response Handling              ← ImplCsharp (tier 5)
## C# Configuration                  ← ImplCsharp (tier 5)
## Kotlin Resource Builder           ← ImplKotlin (tier 6)
## Kotlin Client Implementation      ← ImplKotlin (tier 6)
## Kotlin Response Handling          ← ImplKotlin (tier 6)
## Kotlin Configuration              ← ImplKotlin (tier 6)
```

Not every transaction needs all 4 sections per language. Minimum when impl sections are present: Resource Builder + Client Implementation.

**Exception**: Error Handling (`IheBase`, `ContentType: edge_case`) may appear after tier 2 sections for readability, since it is reference material rather than normative spec.

---

## Footer Metadata Format

Every H2 section closes with a metadata block. `SourceTier` is **mandatory** on all H2 sections:

```
Transaction: ITI-57
Layer: standard
ContentType: spec
SourceTier: IheBase
```

Valid `SourceTier` values for the footer are the **enum names** exactly as defined: `IheBase`, `ChEpd`, `Authoritative`, `ImplShared`, `ImplCsharp`, `ImplKotlin`.

---

## Tier Assignment Rules

### IheBase
- Content derived directly from IHE Technical Framework volumes or FHIR R4 core spec
- Uses normative language (SHALL, SHOULD, MAY) from the base standard
- No Swiss-specific constraints

### ChEpd
- Content from `fhir.ch/ig/ch-epr-fhir/` (CH-EPR FHIR Implementation Guide)
- Swiss EPD workflow specifics: DADM/HCP/PAT roles, community isolation, EPR-SPID
- References to LDEP, ODEP, EPDV-EDI (link to `corpus/legal/`, do not duplicate legal text)
- `cross_boundary: true` when the section describes token propagation or protocol translation across community boundaries

### Authoritative
- eHealthSuisse "by example" walkthroughs (`ehealthsuisse.github.io/EPR-by-example/`)
- Community documentation, deployment guides
- Must not contradict tier 1 or tier 2 content — if conflict exists, note it and defer to the higher tier

### ImplShared
- SOAP envelope templates, XML namespace declarations, XSD references
- Reusable patterns that apply to both C# and Kotlin (or any other language)
- `ContentType: reference_impl`

### ImplCsharp
- C# client code using `HttpClient` (with `IHttpClientFactory`), `System.Xml.Linq`, or FHIR .NET SDK (Hl7.Fhir.R4)
- Up to 4 H2 sections: Resource Builder (`reference_impl`), Client Implementation (`reference_impl`), Response Handling (`edge_case`), Configuration (`reference_impl`)
- Resource Builder MUST include all Swiss extensions from ChEpd sections of the same file
- Must include `using` statements and be compilable in isolation

### ImplKotlin
- Kotlin client code using Ktor HttpClient or OkHttp (not `java.net.http`), kotlinx.serialization, or HAPI FHIR
- Up to 4 H2 sections: Resource Builder (`reference_impl`), Client Implementation (`reference_impl`), Response Handling (`edge_case`), Configuration (`reference_impl`)
- Resource Builder MUST include all Swiss extensions from ChEpd sections of the same file
- Must include `import` statements and be compilable in isolation

---

## Tier-to-Category Mapping

Not all tiers apply to all corpus categories:

| Category | Applicable tiers |
|----------|-----------------|
| IHE transactions (`corpus/IHE/`) | All 6 tiers |
| FHIR profiles (`corpus/FHIR/`) | `IheBase`, `ChEpd`, `Authoritative` |
| Legal texts (`corpus/legal/`) | `ChEpd` only (laws are Swiss by definition) |
| Configuration (`corpus/config/`) | `ImplShared` (cross-cutting config) |
| Internal docs (`corpus/internal/`) | `ImplShared` (repo-internal documentation) |

---

## Manifest Source Tier

In `manifest.json`, each source URL carries a numeric `tier` (1, 2, or 3) indicating the **source precedence**, not the `SourceTier` enum. The worker maps source tier to `SourceTier` enum:

| `manifest.json` tier | Maps to `SourceTier` |
|----------------------|---------------------|
| `1` | `IheBase` or `ChEpd` (depending on URL domain — `profiles.ihe.net` → `IheBase`, `fhir.ch` → `ChEpd`) |
| `2` | `Authoritative` |
| `3` | `Authoritative` (lower confidence) |
| *(generated)* | `ImplShared`, `ImplCsharp`, `ImplKotlin` |

Implementation sections (tiers 4-6) are not sourced from URLs — they are generated by the worker based on the spec content from tiers 1-2.

---

## Conflict Resolution

When content from different tiers conflicts:

1. **Lower tier wins** — `IheBase` overrides `ChEpd` overrides `Authoritative`
2. **Swiss extensions narrow, never widen** — `ChEpd` can add constraints to `IheBase` but cannot relax them
3. **Implementation must match spec** — `ImplCsharp`/`ImplKotlin` must implement what tiers 1-2 specify
4. **Note conflicts explicitly** — if a tier 3 source contradicts tier 1, include a note: `> Note: This contradicts IHE TF Vol. 2 §X.Y. Defer to the base standard.`
