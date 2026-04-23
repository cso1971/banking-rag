# Skill: EPD Source Registry

> Authoritative source URLs, domains, and access patterns for Swiss EPD corpus generation. Used by IHE, FHIR, and Legal workers to locate and fetch specification content.

---

## Source Domains and Trust

| Domain | Trust level | Content | Tier mapping |
|--------|------------|---------|--------------|
| `profiles.ihe.net` | Authoritative | IHE Technical Framework volumes, transaction supplements | `IheBase` |
| `fhir.ch/ig/ch-epr-fhir/` | Authoritative | CH-EPR FHIR Implementation Guide (Swiss national extension) | `ChEpd` |
| `fhir.ch/ig/ch-epr-term/` | Authoritative | CH EPR terminology (ValueSets, CodeSystems) | `ChEpd` |
| `ehealthsuisse.github.io/EPR-by-example/` | Secondary | Walkthrough examples with SOAP/XML samples | `Authoritative` (tier 3) |
| `www.fedlex.admin.ch` | Authoritative | Swiss federal law (LDEP, ODEP, EPDV-EDI) | `ChEpd` (legal) |
| `hl7.org/fhir/R4/` | Authoritative | FHIR R4 core specification | `IheBase` |
| `gazelle.ihe.net` | Reference | IHE Gazelle test definitions and assertions | `Authoritative` |

---

## IHE Transaction Sources

### CH-EPR FHIR IG Transactions (primary — tier 1)

Base URL pattern: `https://fhir.ch/ig/ch-epr-fhir/{transaction-id}.html`

| Transaction | URL | Notes |
|------------|-----|-------|
| ITI-71 | `https://fhir.ch/ig/ch-epr-fhir/iti-71.html` | Get Access Token — OAuth2 |
| ITI-72 | `https://fhir.ch/ig/ch-epr-fhir/iti-72.html` | Incorporate Access Token |
| ITI-103 | `https://fhir.ch/ig/ch-epr-fhir/iti-103.html` | Get Authorization Server Metadata |
| ITI-83 | `https://fhir.ch/ig/ch-epr-fhir/iti-83.html` | PIXm Patient Identifier Cross-reference Query |
| ITI-104 | `https://fhir.ch/ig/ch-epr-fhir/iti-104.html` | Patient Identity Feed FHIR |
| ITI-119 | `https://fhir.ch/ig/ch-epr-fhir/iti-119.html` | Patient Demographics Match |
| ITI-65 | `https://fhir.ch/ig/ch-epr-fhir/iti-65.html` | Provide Document Bundle (MHD) |
| ITI-67 | `https://fhir.ch/ig/ch-epr-fhir/iti-67.html` | Find Document References (MHD) |
| ITI-68 | `https://fhir.ch/ig/ch-epr-fhir/iti-68.html` | Retrieve Document (MHD) |
| CH:MHD-1 | `https://fhir.ch/ig/ch-epr-fhir/ch-mhd-1.html` | Update Document Metadata |
| ITI-20 | `https://fhir.ch/ig/ch-epr-fhir/iti-20.html` | Record Audit Event (ATNA) |
| ITI-81 | `https://fhir.ch/ig/ch-epr-fhir/iti-81.html` | Retrieve ATNA Audit Event |
| ITI-90 | `https://fhir.ch/ig/ch-epr-fhir/iti-90.html` | Find Matching Care Services (mCSD) |
| ITI-130 | `https://fhir.ch/ig/ch-epr-fhir/iti-130.html` | Care Services Feed (mCSD) |
| PPQ-3 | `https://fhir.ch/ig/ch-epr-fhir/ppq-3.html` | Mobile Privacy Policy Feed |
| PPQ-4 | `https://fhir.ch/ig/ch-epr-fhir/ppq-4.html` | Mobile Privacy Policy Bundle Feed |
| PPQ-5 | `https://fhir.ch/ig/ch-epr-fhir/ppq-5.html` | Mobile Privacy Policy Retrieve |

### IHE.net Profile Transactions (primary — tier 1)

| Transaction | URL | Notes |
|------------|-----|-------|
| ITI-78 | `https://profiles.ihe.net/ITI/PDQm/ITI-78.html` | PDQm — base IHE profile (not CH-specific) |
| ITI-65 | `https://profiles.ihe.net/ITI/MHD/ITI-65.html` | MHD base profile — use alongside CH-EPR version |
| ITI-67 | `https://profiles.ihe.net/ITI/MHD/ITI-67.html` | MHD Find Document References — base profile |
| ITI-68 | `https://profiles.ihe.net/ITI/MHD/ITI-68.html` | MHD Retrieve Document — base profile |

**Dual-source transactions**: ITI-65, ITI-67, ITI-68 have both a `profiles.ihe.net` (IheBase) and a `fhir.ch` (ChEpd) source. Workers must fetch both and use the IHE base for tier 1 content and the CH extension for tier 2 content.

### eHealthSuisse "By Example" (secondary — tier 2)

Base URL pattern: `https://ehealthsuisse.github.io/EPR-by-example/{ExampleName}/`

| Transaction | URL | Notes |
|------------|-----|-------|
| ITI-18 | `https://ehealthsuisse.github.io/EPR-by-example/RegistryStoredQuery/` | Registry Stored Query — SOAP/XDS |
| ITI-41 | `https://ehealthsuisse.github.io/EPR-by-example/ProvideAndRegister/` | Provide and Register — SOAP/XDS |
| ITI-43 | `https://ehealthsuisse.github.io/EPR-by-example/RetrieveDocumentSet/` | Retrieve Document Set — SOAP/XDS |

These are the only SOAP/XDS transactions in the manifest. They have no `fhir.ch` primary source — the "by example" site is their best available documentation.

---

## FHIR Profile Sources

Base URL pattern: `https://fhir.ch/ig/ch-epr-fhir/StructureDefinition-{profile-id}.html`

| Profile | URL |
|---------|-----|
| CH EPR DocumentReference | `https://fhir.ch/ig/ch-epr-fhir/StructureDefinition-ch-epr-documentreference.html` |
| CH EPR DocumentManifest | `https://fhir.ch/ig/ch-epr-fhir/StructureDefinition-ch-epr-documentmanifest.html` |
| CH MHD Provide Document Bundle | `https://fhir.ch/ig/ch-epr-fhir/StructureDefinition-ch-mhd-provide-document-bundle.html` |
| CH PIXm Patient | `https://fhir.ch/ig/ch-epr-fhir/StructureDefinition-ch-pixm-patient.html` |
| CH EPR AuditEvent | `https://fhir.ch/ig/ch-epr-fhir/StructureDefinition-ch-epr-auditevent.html` |

### Supplementary FHIR Resources

| Resource | URL | Use |
|----------|-----|-----|
| CH EPR FHIR IG home | `https://fhir.ch/ig/ch-epr-fhir/index.html` | IG overview, actors, groupings |
| CH EPR Term IG | `https://fhir.ch/ig/ch-epr-term/index.html` | ValueSets and CodeSystems |
| FHIR R4 DocumentReference | `https://hl7.org/fhir/R4/documentreference.html` | Base resource definition |
| FHIR R4 AuditEvent | `https://hl7.org/fhir/R4/auditevent.html` | Base resource definition |
| FHIR R4 Patient | `https://hl7.org/fhir/R4/patient.html` | Base resource definition |
| FHIR R4 Bundle | `https://hl7.org/fhir/R4/bundle.html` | Base resource for MHD transactions |

---

## Legal Sources

| Law | URL | Language | Notes |
|-----|-----|----------|-------|
| EPDG (LDEP) | `https://www.fedlex.admin.ch/eli/cc/2017/205/de` | DE | Bundesgesetz ueber das elektronische Patientendossier |
| EPDV (ODEP) | `https://www.fedlex.admin.ch/eli/cc/2017/206/de` | DE | Verordnung ueber das elektronische Patientendossier |
| EPDV-EDI | `https://www.fedlex.admin.ch/eli/cc/2017/207/de` | DE | Verordnung des EDI |

### Fedlex URL Patterns

- Consolidated version (current): `https://www.fedlex.admin.ch/eli/cc/{year}/{number}/{lang}`
- Languages: `de`, `fr`, `it` (all three are authoritative in Swiss law)
- The manifest currently targets `de` only; French and Italian versions may be added later

### Legal Cross-Reference Format

When IHE or config files reference a legal provision, use:
- `LDEP Art. {N}` for the federal act
- `ODEP Art. {N}` for the ordinance
- `EPDV-EDI Anhang {N}` for EDI ordinance appendices

---

## OID and Terminology Registries

| Registry | URL | Use |
|----------|-----|-----|
| oid.refdata.ch | `https://oid.refdata.ch/` | Swiss OID registry — lookup community OIDs, EPR-SPID namespace |
| fhir.ch CodeSystems | `https://fhir.ch/ig/ch-epr-term/CodeSystem/` | EPD-specific code systems |
| fhir.ch ValueSets | `https://fhir.ch/ig/ch-epr-term/ValueSet/` | EPD-specific value sets |
| IHE Formatcode | `https://profiles.ihe.net/fhir/ihe.formatcode.fhir/` | Document format codes |

---

## Fetching Guidelines

### Rate Limiting
- `fhir.ch` and `profiles.ihe.net`: no known rate limits, but be respectful — max 2 concurrent requests
- `fedlex.admin.ch`: no API; HTML scraping only. Single sequential requests recommended
- `ehealthsuisse.github.io`: GitHub Pages — generous limits but single sequential requests

### Content Extraction
- **FHIR IG pages** (`fhir.ch`): main content is in a `<div>` with narrative text, constraint tables, and examples. Look for the narrative tab content.
- **IHE TF pages** (`profiles.ihe.net`): similar structure to FHIR IG pages. Transaction details are in the main content area.
- **Fedlex pages**: legal text is in structured HTML with article numbers. Extract article-by-article.
- **EPR-by-example**: each page has SOAP request/response examples in `<pre>` blocks.

### Caching
- Workers should report the fetch date in their Generation Report
- The orchestrator records all fetch dates in `resources.md`
- Source content does not change frequently (quarterly IG releases, annual law revisions)

---

## Source-to-SourceTier Mapping Quick Reference

When a worker fetches a URL, assign `SourceTier` based on the domain:

| URL domain | `SourceTier` |
|------------|-------------|
| `profiles.ihe.net` | `IheBase` |
| `hl7.org/fhir` | `IheBase` |
| `fhir.ch/ig/ch-epr-fhir/` | `ChEpd` |
| `fhir.ch/ig/ch-epr-term/` | `ChEpd` |
| `fedlex.admin.ch` | `ChEpd` |
| `ehealthsuisse.github.io` | `Authoritative` |
| *(generated by worker)* | `ImplShared`, `ImplCsharp`, or `ImplKotlin` |
