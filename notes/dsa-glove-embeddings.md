# GloVe: Global Vectors for Word Representation

GloVe (Pennington, Socher & Manning, 2014) learns word vectors not by
scanning windows one pair at a time like Word2Vec, but by factorizing
the whole corpus's word–word co-occurrence matrix at once. The key
insight: ratios of co-occurrence probabilities carry meaning, and the
vectors should be trained so their dot products reproduce those
statistics.

## How It Works

First count X[i,j]: how often word j appears near word i (weighted by
distance). Then P(j|i) = X[i,j] / X[i] is the probability of seeing j
given i. GloVe trains vectors w_i, w_j and biases so that
w_i · w_j + b_i + b_j ≈ log X[i,j], minimizing a weighted squared
error. The weight f(x) = min(1, (x/100)^0.75) stops very frequent
pairs from dominating and ignores zero counts. Because log-ratios are
differences of logs, this makes vector differences encode meaning:
w_king - w_man + w_woman lands near w_queen.

## Worked Example

Toy counts: "ice" and "steam" each co-occur with context words
200 times in total.

- "solid": with ice 40 times, with steam 4 times.
  P(solid|ice) = 40/200 = 0.20; P(solid|steam) = 4/200 = 0.02.
  Ratio = 0.20/0.02 = 10 — "solid" strongly points to ice.
- "gas": with ice 2, with steam 30. Ratio =
  (2/200)/(30/200) = 0.01/0.15 ≈ 0.067 — strongly points to steam.
- "water": 30 with each. Ratio = 0.15/0.15 = 1 — related to both,
  discriminates neither.

So the ratio, not the raw probabilities, is the signal — and GloVe's
objective is built to make (w_ice - w_steam) · w_solid ≈ log 10.
The weighting: f(5) = (5/100)^0.75 ≈ 0.106, while f(200) = 1 (capped).

```csharp
// GloVe weighting function f(x) = min(1, (x / xMax)^alpha).
static double Weight(double count, double xMax = 100, double alpha = 0.75)
    => count <= 0 ? 0 : Math.Min(1.0, Math.Pow(count / xMax, alpha));

// Weight(5) ≈ 0.106, Weight(100) = 1, Weight(200) = 1 (capped)
```

## Complexity and Pitfalls

Building the co-occurrence matrix costs one pass over the corpus;
training then iterates over non-zero entries only, which is far fewer
than all word pairs. Pitfalls: the matrix for a large vocabulary is
big (though sparse); like Word2Vec, GloVe gives one static vector per
word with no OOV or polysemy handling; results depend on window size
and the xMax/alpha constants; and pre-trained GloVe vectors reflect
the biases of their training corpus (Wikipedia + Gigaword, or Common
Crawl).

## Key Takeaways

- GloVe factorizes global co-occurrence counts; Word2Vec predicts
  local windows — both end with similar-quality static vectors.
- Co-occurrence ratios carry the meaning: solid gives ratio 10 for
  ice vs steam, gas ≈ 0.067, water exactly 1.
- Objective: w_i · w_j + b_i + b_j ≈ log X[i,j], weighted by
  f(x) = min(1, (x/100)^0.75).
- Still static and OOV-blind; contextual models superseded it.
