# Semantic Search

Semantic search finds documents by meaning rather than exact keywords. A query
like "how do I reset my password" should match a help page titled "Recovering
account access" even though they share almost no words. It is the user-facing
system built on embeddings, and in practice it usually blends semantic and
keyword signals instead of choosing one.

## How It Works

Documents are split into chunks, each chunk is embedded into a vector, and the
vectors go into a vector index. At query time the query is embedded with the
same model and the nearest chunks by cosine similarity are returned. Production
systems typically run hybrid search: BM25 for exact terms, dense retrieval for
meaning, then fuse the two rankings (for example with reciprocal rank fusion
or a weighted score blend), optionally followed by a reranker. Chunking
choices — size, overlap, keeping headings with their text — often matter as
much as the embedding model.

## Worked Example

Two unit vectors show the geometry: query [0.6, 0.8] and document [0.8, 0.6]
have dot product 0.48 + 0.48 = 0.96, and since both have length 1, their
cosine similarity is exactly 0.96 — very close in meaning, in this toy space.

Now blend signals for one candidate: normalized BM25 score 0.80, cosine
similarity 0.72, weight alpha = 0.4 on the keyword side. Hybrid score =
0.4 x 0.80 + 0.6 x 0.72 = 0.32 + 0.432 = 0.752. Raising alpha favours exact
matches; lowering it favours paraphrases.

Evaluate the result list: if the top 10 results contain 7 relevant documents
out of 20 relevant in the corpus, precision@10 is 7/10 = 0.70, recall@10 is
7/20 = 0.35, and F1 is about 0.4667. High precision with low recall means the
first page looks great while most answers stay buried — a common semantic
search failure that better chunking or hybrid retrieval can fix.

```csharp
// Weighted hybrid score: keyword signal + semantic signal.
static double HybridScore(double bm25Normalized, double cosine, double alpha)
    => alpha * bm25Normalized + (1 - alpha) * cosine;

// HybridScore(0.80, 0.72, 0.4) -> 0.752
// Cosine of unit vectors [0.6, 0.8] and [0.8, 0.6] -> 0.96
// Precision@10 = 0.70, recall@10 = 0.35, F1 -> about 0.4667
```

## Complexity and Pitfalls

Indexing cost is embedding every chunk once; query cost is one embedding plus
an approximate nearest-neighbour lookup, so it scales well. Pitfalls: chunks
that are too large dilute the embedding with unrelated text, chunks that are
too small lose context; embedding models have token limits, so oversized
chunks get silently truncated; similarity thresholds do not transfer between
models or corpora, so a magic 0.8 cutoff is fragile; and semantic search can
return fluent, on-topic, wrong documents — relevance still needs evaluation
with real queries and judgements, not demo queries.

## Key Takeaways

- Semantic search ranks by embedding similarity, matching paraphrases that
  keyword search misses.
- Hybrid blending is the norm: 0.4 x 0.80 + 0.6 x 0.72 = 0.752 here.
- Chunking quality drives results as much as the embedding model does.
- Measure with precision and recall (0.70 and 0.35 in the example), not with a
  few hand-picked demo queries.
