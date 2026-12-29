# Reranking

Reranking is a second pass over search results: a fast first stage retrieves a
few hundred candidates, then a slower, smarter model re-scores just those
candidates and reorders them. It is how production search and RAG pipelines
combine the speed of BM25 or dense retrieval with the judgement of a model that
actually reads the query and document together.

## How It Works

The first stage (BM25, dense retrieval, or both) is optimized for recall — get
the right document somewhere in the top 100. The reranker is usually a
cross-encoder: it feeds the query and one candidate document through a
transformer jointly, so attention can compare them token by token, and outputs
a relevance score. That joint reading is far more accurate than comparing
precomputed vectors, but it cannot be precomputed, so it only runs on the
short candidate list. Quality is measured with ranking metrics such as MRR
(where the first relevant result lands) and NDCG (graded relevance, discounted
by position).

## Worked Example

Four candidates have relevance grades [1, 3, 0, 2] in the order stage one
returned them (3 is best). Discounted cumulative gain divides each grade by
log2(position + 1):

- Before reranking: DCG = 1/1 + 3/log2(3) + 0/log2(4) + 2/log2(5) = about
  3.7541.
- Ideal order [3, 2, 1, 0]: DCG = about 4.7619.
- NDCG before = 3.7541 / 4.7619 = about 0.7884; after a perfect rerank it is
  1.0.

MRR tells the same story simply: the first strongly relevant document (grade 2
or more) sits at rank 2 before reranking, giving reciprocal rank 1/2 = 0.5,
and at rank 1 after, giving 1.0.

Latency decides the candidate count: at an illustrative 8 ms per cross-encoder
scoring, reranking 100 candidates costs about 800 ms, while the top 20 costs
about 160 ms — usually the right trade for interactive search.

```csharp
// Discounted cumulative gain of graded relevance scores.
static double Dcg(int[] relevance)
{
    double total = 0;
    for (int i = 0; i < relevance.Length; i++)
        total += relevance[i] / Math.Log2(i + 2); // position i+1
    return total;
}

// Dcg([1, 3, 0, 2]) -> about 3.7541
// Dcg([3, 2, 1, 0]) -> about 4.7619  (ideal)
// NDCG = 3.7541 / 4.7619 -> about 0.7884
```

## Complexity and Pitfalls

Reranking cost is candidates x per-pair scoring cost, so the candidate list is
the latency knob; batching on a GPU helps. Pitfalls: a reranker cannot rescue
a document stage one never retrieved, so recall at the first stage caps
everything; cross-encoders have input length limits, so long documents need
chunking or truncation, which can cut the relevant passage; and optimizing
NDCG on stale judgements can overfit yesterday's notion of relevance. Scores
are also uncalibrated across queries — fine for ordering one list, risky for
thresholding.

## Key Takeaways

- Stage one retrieves for recall; the reranker reorders for precision.
- Cross-encoders read query and document together — accurate, but per-pair
  cost limits them to a short candidate list.
- In the example, reranking lifted NDCG from about 0.7884 to 1.0 and MRR from
  0.5 to 1.0.
- Budget latency by candidate count: 100 candidates at 8 ms each is 800 ms,
  top 20 is 160 ms.
