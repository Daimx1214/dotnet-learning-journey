# Cosine Similarity

Cosine similarity measures how alike two vectors are by the angle between
them, ignoring their lengths. It is the default comparison for text documents
represented as TF-IDF vectors, for embeddings in semantic search, and for
user-preference vectors in recommender systems. Two documents about the same
topic point in nearly the same direction even if one is ten times longer, and
cosine similarity captures exactly that while Euclidean distance would be
dominated by the length difference.

## How It Works

Cosine similarity is the dot product divided by the product of the lengths:
cos(θ) = (a · b) / (||a|| · ||b||), where ||a|| = √(Σ aᵢ²). The result lies
between -1 and 1: 1 means identical direction, 0 means orthogonal (no shared
components, for text: no words in common), and -1 means exactly opposite.
Because each vector is divided by its own length, scaling a vector by any
positive constant changes nothing. For non-negative data such as word counts
or TF-IDF weights, the value naturally falls in [0, 1]. Pre-normalizing every
vector to unit length turns similarity into a plain dot product, which is how
vector databases answer nearest-neighbour queries fast.

## Worked Example

Take document vectors a = [2, 1, 0] and b = [1, 2, 0] over a three-word
vocabulary. The dot product is 2·1 + 1·2 + 0·0 = 4. Each length is
√(4 + 1 + 0) = √5 ≈ 2.236, so cosine similarity = 4 / (√5 · √5) = 4/5 = 0.8.
The angle between them is arccos(0.8) ≈ 36.9°. They share both active words
but with swapped emphasis, so a high-but-not-perfect 0.8 makes sense. For a
second check, a = [3, 4] and b = [4, 3] have dot product 12 + 12 = 24 and
lengths 5 and 5, giving 24/25 = 0.96, an angle of about 16.3°. And doubling
a document, a = [4, 2, 0] against b = [1, 2, 0], still gives
(4 + 4) / (√20 · √5) = 8/10 = 0.8: length truly does not matter.

```csharp
// Cosine similarity; returns 0 if either vector is all zeros.
static double CosineSimilarity(double[] a, double[] b)
{
    double dot = 0, normA = 0, normB = 0;
    for (int i = 0; i < a.Length; i++)
    {
        dot += a[i] * b[i];
        normA += a[i] * a[i];
        normB += b[i] * b[i];
    }
    if (normA == 0 || normB == 0) return 0;
    return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
}
// CosineSimilarity([2, 1, 0], [1, 2, 0]) == 0.8
// CosineSimilarity([3, 4], [4, 3]) == 0.96
```

## Complexity and Pitfalls

One comparison costs O(d) in the dimension; for sparse text vectors only the
shared non-zero entries matter, so an inverted index makes search over a
corpus much cheaper than comparing against every document. Pitfalls: a zero
vector has no direction, so similarity is undefined and must be handled
explicitly. Cosine similarity ignores magnitude even when magnitude carries
meaning, such as rating counts or purchase amounts. In high dimensions,
random vectors are nearly orthogonal, so similarities cluster near 0 and small
differences become hard to interpret. Finally, it measures direction only:
[100, 1] and [1, 0.01] are "identical" to cosine, which may or may not be what
your application wants.

## Key Takeaways

- Cosine similarity = dot product over the product of lengths, in [-1, 1],
  and invariant to positive scaling.
- [2, 1, 0] versus [1, 2, 0] gives exactly 0.8 (angle ≈ 36.9°); [3, 4]
  versus [4, 3] gives 0.96.
- It is the standard metric for TF-IDF documents and embeddings because it
  compares content mix, not size.
- Handle zero vectors, and remember magnitude information is discarded.
