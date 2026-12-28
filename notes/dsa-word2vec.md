# Word2Vec: Skip-Gram and CBOW

Word2Vec (Mikolov et al., 2013) learns dense word vectors from raw text
by predicting words from their neighbours. It builds on the general
idea in the word-embeddings note: words used in similar contexts end up
with similar vectors, so cosine similarity becomes meaningful. Two
architectures exist — CBOW predicts a word from its context, while
skip-gram predicts the context from one word.

## How It Works

Training slides a window over the corpus. With window size 2 over
"the cat sat on the mat", the centre word "cat" generates skip-gram
pairs (cat, the) and (cat, sat); "sat" generates (sat, the), (sat, cat),
(sat, on), (sat, the). Each word has an input vector and an output
vector; the model scores a pair by their dot product and wants true
neighbours to score high. A full softmax over a vocabulary of, say,
100,000 words per pair is expensive, so negative sampling replaces it:
for each true pair, sample k random "negative" words (often 5–20) and
train a logistic classifier to tell true neighbours from noise.
Frequent words like "the" are subsampled so they do not dominate.

## Worked Example

Suppose the output scores for three candidate context words are
2, 1, and 0. Softmax turns them into probabilities:

- e^2 ≈ 7.389, e^1 ≈ 2.718, e^0 = 1; sum ≈ 11.107.
- Probabilities: 7.389/11.107 ≈ 0.665, 2.718/11.107 ≈ 0.245,
  1/11.107 ≈ 0.090 — they sum to 1.000.
- If the true neighbour is the first word, the loss is
  -ln(0.665) ≈ 0.408; gradient descent raises its score and lowers
  the others.

With negative sampling and k = 5, each true pair updates only
1 + 5 = 6 output vectors instead of all 100,000 — roughly a
16,000x reduction in output-layer work per pair.

```csharp
// Softmax over candidate context-word scores.
static double[] Softmax(double[] scores)
{
    double max = scores.Max(); // subtract for numerical stability
    double[] exps = scores.Select(s => Math.Exp(s - max)).ToArray();
    double sum = exps.Sum();
    return exps.Select(e => e / sum).ToArray();
}

// Softmax(new[] { 2.0, 1.0, 0.0 }) -> [0.665, 0.245, 0.090]
```

## Complexity and Pitfalls

Training is roughly O(corpus tokens × window × (k+1) × dimension),
which is fast enough to train on billions of words on one machine.
Pitfalls: one vector per word means polysemy is averaged away ("bank"
the river and "bank" the money share a vector); rare words get poor
vectors; out-of-vocabulary words have no vector at all (fastText fixes
this with subwords); and the vectors encode corpus biases. Window
size matters too — small windows capture syntax, large windows capture
topic.

## Key Takeaways

- CBOW predicts the centre from context; skip-gram predicts context
  from the centre and usually wins on rare words.
- Negative sampling replaces a 100k-way softmax with 1 + k logistic
  decisions per pair.
- Scores 2, 1, 0 softmax to about 0.665 / 0.245 / 0.090.
- One static vector per word: no context sensitivity, no OOV handling.
