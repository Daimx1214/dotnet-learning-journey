# Dense Retrieval

Dense retrieval represents queries and documents as vectors (embeddings) from a
neural encoder, and ranks documents by vector similarity instead of shared
keywords. Because the vectors capture meaning, a query about "automobiles" can
retrieve a document about "cars" even with no overlapping words — the main
advantage over BM25-style lexical search.

## How It Works

A bi-encoder encodes the query and each document separately into fixed-size
vectors, typically a few hundred dimensions. Document vectors are computed
offline and stored in an index; at query time only the query is encoded, then
the nearest document vectors are found. Similarity is usually cosine similarity
or dot product (identical ranking if vectors are normalized to unit length).
Exact nearest-neighbour search over millions of vectors is too slow, so
approximate nearest neighbour (ANN) indexes such as HNSW trade a little recall
for large speed gains. Training uses contrastive learning: relevant pairs are
pulled together, irrelevant pairs pushed apart.

## Worked Example

Use toy 3-dimensional vectors. Query q = [1, 2, 3] has norm sqrt(14) = about
3.7417. Compare two documents:

- d1 = [2, 0, 1]: dot product with q is 1x2 + 2x0 + 3x1 = 5. Cosine similarity
  is 5 / (3.7417 x sqrt(5)) = about 0.5976.
- d2 = [1, 2, 2]: dot product is 1 + 4 + 6 = 11. Cosine similarity is 11 /
  (3.7417 x 3) = about 0.9800.

So d2 ranks far above d1: it points in nearly the same direction as the query.
Note cosine ignores magnitude — scaling d2 by 10 would leave its cosine at
0.9800 while multiplying its dot product by 10, which is why normalization
conventions must match between indexing and querying.

Storage is real too: 1 million documents at 768 dimensions in float32 need
1,000,000 x 768 x 4 = about 3.07 GB; quantizing to int8 cuts that to about
0.77 GB.

```csharp
// Cosine similarity between a query and a document vector.
static double Cosine(double[] a, double[] b)
{
    double dot = a.Zip(b, (x, y) => x * y).Sum();
    double normA = Math.Sqrt(a.Sum(x => x * x));
    double normB = Math.Sqrt(b.Sum(y => y * y));
    return dot / (normA * normB);
}

// Cosine([1, 2, 3], [2, 0, 1]) -> about 0.5976
// Cosine([1, 2, 3], [1, 2, 2]) -> about 0.9800
```

## Complexity and Pitfalls

Encoding documents is a one-off offline cost; queries cost one encoding plus an
ANN lookup, roughly logarithmic in corpus size with HNSW. Pitfalls: exact
identifiers, codes, and rare names embed poorly, so dense retrieval alone
misses precise matches that BM25 nails — hybrid search exists for this reason.
Embeddings also drift when the model is upgraded, forcing a full re-index, and
ANN recall below 100% means some true neighbours silently never appear.
Finally, similarity is not relevance: a document can be on-topic yet wrong,
outdated, or low quality.

## Key Takeaways

- Queries and documents become vectors; ranking is nearest-neighbour search.
- Cosine similarity measures direction: d2 scored 0.9800 against the query,
  d1 only 0.5976.
- ANN indexes (HNSW) make million-scale search fast at a small recall cost.
- Dense retrieval wins on meaning, loses on exact terms — pair it with BM25.
