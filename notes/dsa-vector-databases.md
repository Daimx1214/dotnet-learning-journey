# Vector Databases and Approximate Nearest Neighbours

A vector database stores embedding vectors and answers one core
query fast: given a query vector, find the k stored vectors most
similar to it. Exact search compares against every vector, which
stops scaling quickly, so vector databases use approximate nearest
neighbour (ANN) indexes that trade a little recall for a lot of
speed. They are the storage layer under RAG, semantic search, and
recommendation systems.

## How It Works

Three index families dominate. **HNSW** builds a layered graph where
each node links to its near neighbours; search greedily walks from
sparse upper layers down to the dense base layer, like a skip list
over geometry. **IVF** clusters vectors into cells (k-means) and
searches only the few cells nearest the query. **Product
quantization (PQ)** compresses vectors by splitting them into
sub-vectors, each replaced by the id of its nearest centroid, so
distances are approximated from lookup tables. Real systems combine
them (IVF-PQ) and add metadata filters, persistence, and updates —
the "database" part around the index.

## Worked Example

One million vectors of dimension 768 (a common embedding size):

- Exact search per query: 1,000,000 × 768 ≈ 768 million
  multiply-adds for dot products alone — fine once, painful at
  thousands of queries per second.
- Raw storage in fp32: 1,000,000 × 768 × 4 bytes = 3.072 GB.
- PQ with 96 sub-quantizers stores 96 bytes per vector instead of
  3072 bytes: 3072/96 = 32x compression, so the same corpus fits in
  about 96 MB, at some recall cost.

HNSW keeps full vectors (plus graph links) but typically examines
only hundreds of candidates per query instead of a million.

```csharp
// Raw fp32 storage for a vector corpus, in GB.
static double StorageGB(long vectors, int dim)
    => vectors * (double)dim * 4 / 1e9;

// StorageGB(1_000_000, 768) = 3.072 GB
// PQ at 96 bytes/vector: 96 MB for the same million (32x smaller)
```

## Complexity and Pitfalls

HNSW search is roughly logarithmic in corpus size with high recall,
but the graph is memory-hungry and deletions/updates are awkward.
IVF needs training data for its clusters and can miss neighbours
across cell boundaries (searching more cells, nprobe, buys recall
back). Pitfalls: tuning for recall on toy data then missing in
production; filtering by metadata after ANN search returning fewer
than k results; mixing vectors from different embedding models in one
index (meaningless distances); and forgetting that for small corpora
— say under 50k vectors — exact search in memory is simpler and
perfectly fast.

## Key Takeaways

- Vector DB = ANN index (HNSW / IVF / PQ) plus storage, filters,
  and updates.
- 1M × 768-dim fp32 vectors = 3.072 GB and ~768M multiply-adds per
  exact query.
- PQ at 96 bytes/vector compresses 32x, trading recall for memory.
- Small corpus? Skip the database; exact cosine search is enough.
