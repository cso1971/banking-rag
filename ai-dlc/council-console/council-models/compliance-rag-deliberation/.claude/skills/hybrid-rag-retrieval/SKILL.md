---
name: hybrid-rag-retrieval
description: >-
  Reference material for designing a multilingual hybrid retrieval pipeline on Qdrant:
  multilingual embedding models (BGE-M3, multilingual-e5-large, jina-embeddings-v3),
  sparse retrieval (BM25 via FastEmbed, SPLADE++, BGE-M3 native sparse), fusion
  strategies (Reciprocal Rank Fusion, Distribution-Based Score Fusion), multilingual
  rerankers (bge-reranker-v2-m3, jina-reranker-v2-base-multilingual), Qdrant Query
  API (prefetch + fusion), payload indexes, and evaluation metrics (nDCG@k, recall@k,
  MRR). Use when the Retrieval Engineer proposes or critiques the retrieval pipeline,
  or when the Knowledge Architect needs to understand which payload fields require
  indexes. NOT authoritative — always verify model cards and Qdrant docs for current
  versions.
---

# Hybrid RAG retrieval — multilingual, compliance-aware

This skill is **reference material for deliberation**. Model capabilities, benchmarks, and APIs evolve; always verify the current model card and the live Qdrant documentation before settling on numbers in `decision.md`.

---

## 1. Multilingual embedding candidates

All three candidates below have good coverage of IT / DE / FR / EN and are self-hostable with permissive licences at the time of writing.

| Model | Family / size | Dims | Multilingual scope | Strengths | Trade-offs |
|-------|---------------|------|--------------------|-----------|------------|
| **BGE-M3** | BAAI, ~560M | 1024 (dense) + sparse (native) + multi-vector | 100+ languages; strong IT/DE/FR/EN | **Dense + sparse + multi-vector in one model**; consistent tokenization across modes; MIRACL-competitive on multilingual | Larger RAM/disk than pure-dense alternatives; sparse vectors can be wide |
| **multilingual-e5-large** | Microsoft, ~560M | 1024 | 94+ languages | Strong pure-dense baseline; well-understood; stable; pairs well with any separate sparse | No native sparse; needs `query:`/`passage:` prefixes for best quality |
| **jina-embeddings-v3** | Jina AI, ~570M | up to 1024 (Matryoshka) | 100+ languages, task-aware via LoRA adapters | **Task-aware**: separate adapters for retrieval, classification, separation; Matryoshka truncation for cheap deployment | Adapter switching adds an operational concern; dual-license (licence check before commercial use) |

### Choosing between them

- Pick **BGE-M3** if you want one family covering dense and sparse with consistent tokenization, and you can afford the footprint.
- Pick **multilingual-e5-large** if you prefer a battle-tested pure-dense baseline and are happy to run BM25 separately for sparse.
- Pick **jina-embeddings-v3** if you want Matryoshka flexibility (e.g. 512-dim in prod, 1024-dim in eval) and task-aware retrieval.

---

## 2. Sparse retrieval strategies

| Strategy | Multilingual behavior | Training required? | Operational cost | Notes |
|----------|-----------------------|--------------------|------------------|-------|
| **BM25 (FastEmbed or per-language analyzer)** | Good for matching exact terms across EN/IT/DE/FR if tokenization is language-aware; weakens on cross-lingual queries | No | Low | Solid baseline. Qdrant stores BM25 as sparse vectors; FastEmbed provides `Qdrant/bm25` |
| **SPLADE++** | Primarily English; multilingual variants exist but less mature | No (pre-trained) | Medium (inference cost per query + ingest) | Learned sparse; good on short queries / keyword recall; heavy if corpus is large |
| **BGE-M3 native sparse** | Multilingual (same scope as BGE-M3 dense) | No | Medium (same model as dense) | Attractive if you already picked BGE-M3; keeps tokenization consistent |

Rule of thumb: when the corpus is multilingual and authored by humans (not scraped), **BM25 or BGE-M3 native sparse** are the safer starting points. SPLADE++ excels on keyword-heavy English workloads.

---

## 3. Fusion strategies

Hybrid search fuses ranked lists from dense and sparse (and possibly more sources). Qdrant's Query API supports fusion natively.

### Reciprocal Rank Fusion (RRF)

```
score_i = sum over sources s:  1 / (k + rank_s(i))
```

- `k` is typically 60 (Elasticsearch default) or 100.
- Does **not** require score normalisation; works well when score distributions differ between sources.
- Robust, zero-tuning, the safest default.

### Distribution-Based Score Fusion (DBSF)

- Normalises each source's scores by its own distribution (e.g. z-score or min-max over the top-N), then combines.
- Better when one source's scores are wildly different in shape (e.g. cosine similarity 0–1 vs BM25 scores that can be >10).
- Typical in multilingual setups: dense scores are tight (0.6–0.9), BM25 scores vary by query length and language.
- Qdrant exposes a DBSF variant in the Query API.

### Weighted sum

- Rarely justified without careful per-source score calibration. Skip unless you have a concrete reason.

**Heuristic**: start with RRF for simplicity; move to DBSF when evaluation shows per-language or per-profile asymmetry (e.g. IT recall lower than EN because BM25 dominates the score distribution).

---

## 4. Multilingual rerankers

Rerankers are **cross-encoders** applied to a top-N candidate set to reorder it.

| Reranker | Multilingual scope | Size | Strengths | Trade-offs |
|----------|---------------------|------|-----------|------------|
| **bge-reranker-v2-m3** | Strong on 100+ languages incl. IT/DE/FR/EN | ~560M | De-facto open multilingual baseline; CPU-runnable for small top-N | Not magic — cannot recover from missing candidates upstream |
| **jina-reranker-v2-base-multilingual** | Multilingual | ~280M | Smaller footprint; strong on common European pairs | Less battle-tested in IT/DE regulatory contexts |

### Reranker budget

Typical setting: fuse top-100 (K3=100), rerank to top-5 or top-10 (K4). Always evaluate **with and without** the reranker; if the reranker does not clearly improve nDCG, its latency cost is not justified.

---

## 5. Qdrant Query API — prefetch + fusion shape

Qdrant supports **named vectors** (multiple vectors per point) and a **Query API** that can prefetch multiple sources and fuse them server-side. Pseudocode (verify against current Qdrant client docs):

```python
client.query_points(
    collection_name="compliance_rag",
    prefetch=[
        Prefetch(query=dense_vec,  using="dense",  limit=100, filter=profile_filter),
        Prefetch(query=sparse_vec, using="sparse", limit=100, filter=profile_filter),
    ],
    query=FusionQuery(fusion=Fusion.RRF),
    limit=30,
    with_payload=True,
    with_vectors=False,
)
```

Where `profile_filter` is built from the caller's context, for example:

```python
# For a Compliance Officer asking in DE about a Swiss obligation
profile_filter = Filter(
    must=[
        FieldCondition(key="jurisdiction",     match=MatchAny(any=["CH", "EU"])),
        FieldCondition(key="authority_level",  match=MatchAny(any=["regulation","circular"])),
    ],
    should=[
        FieldCondition(key="language",         match=MatchValue(value="de")),
    ],
)
```

After server-side fusion, the top-30 candidates are passed to the reranker to produce a final top-5 or top-10.

---

## 6. Payload indexes (what to index in Qdrant)

A payload field is **not filterable efficiently** unless it has a payload index. Candidates (final set chosen by the council):

| Field | Payload index type |
|-------|---------------------|
| `jurisdiction` | keyword |
| `authority_level` | keyword |
| `regulation_id` | keyword |
| `article_or_margin` | keyword |
| `effective_date` | datetime (range) |
| `language` | keyword |
| `audience` | keyword (multi-value) |
| `owner_role` | keyword |
| `procedure_id` | keyword |

Do **not** index purely informational fields (`source_file`, `heading_path`, `content_hash`, `title`, `ingested_at`) — they waste memory and RPS.

---

## 7. Evaluation

### Metrics

| Metric | What it measures | When to use |
|--------|------------------|-------------|
| **recall@k** | Did the relevant chunk make it into top-k? | Baseline gate — if recall@20 is low, nothing downstream helps |
| **nDCG@k** | Position-aware quality of the ranking | Primary overall metric |
| **MRR** | How early the first relevant chunk appears | Useful for "one authoritative citation" intents (Compliance Officer) |

### Stratification

Report metrics **per profile × per language**. Averaging hides the failure mode that a multilingual RAG is most likely to develop: asymmetric quality across languages.

### Golden-set methodology

- Build a set of **at least 40–60** golden queries total, with coverage targets:
  - ≥ 5 queries per profile (7 profiles → ≥ 35 base queries).
  - ≥ 20% of queries in each of IT / DE / FR / EN (or adapted to the target language mix).
  - Include **adversarial** queries (out-of-scope, ambiguous language, outdated regulatory references).
- Each golden query specifies: profile, language, intent, expected chunk(s), verdict criterion.
- Version the golden set; refresh when the corpus changes materially.

### Thresholds that gate deployment

The council should set, in `decision.md`, explicit thresholds such as:

- recall@20 ≥ X per profile × language cell.
- nDCG@10 ≥ Y overall, with no cell below Y - Δ.
- MRR ≥ Z on the Compliance-Officer + Risk-Manager slice.

If thresholds are missed: go back to Phase B choices (embedding, sparse, fusion, reranker) rather than shipping.

---

## 8. Operational notes

- **Latency budget** interactive: dense embed (~30–80 ms) + sparse embed (~10–30 ms) + Qdrant query with fusion (~10–40 ms) + reranker on top-30 (~100–300 ms CPU, depending on model and CPU). Total ~150–450 ms. GPU removes most of the reranker cost.
- **RAM**: BGE-M3 in FP16 ~1.1 GB, multilingual-e5-large ~1.1 GB, jina-v3 ~1.1 GB. Reranker bge-reranker-v2-m3 ~1.1 GB. Plan accordingly.
- **Cold start**: the first query after model load is 3–10× slower; consider a warm-up call on service start.
- **Quantization**: int8 quantization typically loses < 1–2% nDCG and halves RAM. Worth evaluating.

---

## 9. How this skill is meant to be used

- The **Retrieval Engineer** uses Sections 1–5 for Phase B proposals (model + sparse + fusion + reranker), Section 6 to align with the Knowledge Architect on payload indexes, and Section 7 for the evaluation plan.
- The **Knowledge Architect** uses Section 6 to decide which payload fields need indexes.
- The **User-Profile Advocate** uses Section 7 to structure the golden-set proposal per profile × language.
- The **Compliance Risk Officer** uses Sections 3, 4, and 7 to stress-test fusion bias, reranker confidence, and evaluation rigour.
