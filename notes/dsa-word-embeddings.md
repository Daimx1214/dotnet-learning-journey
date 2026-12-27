# Word Embeddings

A word embedding represents each word as a dense vector of real numbers,
learned so that words used in similar contexts end up with similar
vectors. It replaces the one-hot encoding — where every word is equally
distant from every other — with a geometry that captures meaning:
"cat" lands near "dog", far from "car", and directions in the space
encode relationships like gender or tense. Embeddings are the input
layer of nearly every NLP model, from word2vec to Transformers.

## How It Works

An embedding layer is a lookup table: a matrix E of shape
vocabulary × dimension, where row i is the vector for word i. Feeding a
word id in returns that row — mathematically a one-hot vector times E,
implemented as an index lookup. The vectors are learned by gradient
descent on some task; classic word2vec learns them by predicting a word
from its neighbors (CBOW) or neighbors from a word (skip-gram), while
modern models learn them end-to-end with the main task. Similarity is
measured by cosine similarity, the dot product of normalized vectors,
which ignores vector length and compares direction only. Parameter count
is vocabulary × dimension: 50,000 words at dimension 300 is 15,000,000
parameters, often the largest single chunk of a small NLP model.

## Worked Example

Toy 3-dimensional embeddings: cat = [0.9, 0.1, 0.2],
dog = [0.85, 0.15, 0.25], car = [0.1, 0.9, 0.3].

- cos(cat, dog) ≈ 0.9960 — nearly the same direction, very similar.
- cos(cat, car) ≈ 0.2713 — much less aligned.

The famous analogy arithmetic: with king = [0.9, 0.8, 0.1],
man = [0.8, 0.2, 0.1], woman = [0.2, 0.2, 0.9], computing
king − man + woman = [0.3, 0.8, 0.9], which in this constructed example
equals queen = [0.3, 0.8, 0.9] exactly (cosine 1.0). Real embeddings only
approximate this — the nearest neighbor of the result is usually
"queen", not an exact match — but the effect is real: the man→woman
direction is roughly consistent across word pairs.

```csharp
// Embedding lookup plus cosine similarity between two word vectors.
static double[] Lookup(double[,] embeddings, int wordId)
{
    int dim = embeddings.GetLength(1);
    var v = new double[dim];
    for (int i = 0; i < dim; i++) v[i] = embeddings[wordId, i];
    return v;
}

static double CosineSimilarity(double[] a, double[] b)
{
    double dot = 0, normA = 0, normB = 0;
    for (int i = 0; i < a.Length; i++)
    {
        dot += a[i] * b[i];
        normA += a[i] * a[i];
        normB += b[i] * b[i];
    }
    return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
}
```

## Complexity and Pitfalls

Lookup is O(dimension) to copy the row; finding nearest neighbors over a
whole vocabulary costs O(vocabulary × dimension) per query unless an
approximate index is used. Pitfalls: static embeddings give one vector
per word, so polysemy collapses — "bank" (river) and "bank" (money)
share a vector; contextual models like BERT fix this. Rare words get
poorly trained vectors, and words missing from the vocabulary need an
unknown-token fallback or subword tokenization. Embeddings also absorb
biases from their training text, which shows up in analogy tests.
Dimension is a trade-off: too small underfits meaning, too large
overfits and bloats the parameter count.

## Key Takeaways

- An embedding is a learned dense vector per word; lookup is a table row
  fetch, parameters = vocabulary × dimension (50k × 300 = 15,000,000).
- Cosine similarity measures meaning closeness: cos(cat, dog) ≈ 0.9960
  vs cos(cat, car) ≈ 0.2713 in the toy example.
- Vector arithmetic captures relations: king − man + woman ≈ queen.
- One static vector per word cannot handle multiple meanings.
