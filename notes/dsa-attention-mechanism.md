# Attention Mechanism

Attention lets a model decide, for each position, which other positions to
listen to and how strongly. It is the core operation of the Transformer
architecture behind modern language models: instead of compressing a whole
sequence into one fixed vector, every token builds its own weighted mix of
the other tokens' information, with weights computed from content
similarity. The standard form is scaled dot-product attention.

## How It Works

Each token produces three vectors: a query Q ("what am I looking for"), a
key K ("what do I contain"), and a value V ("what I pass along if
selected"). For one query, scores against all keys are
score_j = (Q · K_j) / √d_k, where d_k is the key dimension. A softmax over
the scores gives attention weights that sum to 1, and the output is the
weighted sum Σ_j weight_j · V_j. The √d_k scaling matters: dot products
of d_k-dimensional vectors grow in magnitude with d_k, and unscaled large
scores push the softmax into regions where gradients nearly vanish. In
practice Q, K, V for all positions are matrices and the whole thing is
softmax(QKᵀ / √d_k) · V; multi-head attention runs several such operations
in parallel with different learned projections.

## Worked Example

One query Q = [1, 0] attends over three tokens with d_k = 2:

- K1 = [1, 0], V1 = [10, 0]
- K2 = [0, 1], V2 = [0, 10]
- K3 = [1, 1], V3 = [10, 10]

Raw dot products Q·K are 1, 0, 1. Dividing by √2 ≈ 1.414 gives scores
0.7071, 0, 0.7071. Softmax: e^0.7071 ≈ 2.0281, e^0 = 1, so the weights
are 2.0281 / 5.0562 ≈ 0.4011, 1 / 5.0562 ≈ 0.1978, and 0.4011 again —
summing to 1. The output is

0.4011·[10, 0] + 0.1978·[0, 10] + 0.4011·[10, 10] ≈ [8.0222, 5.9889].

Tokens 1 and 3, whose keys align with the query, dominate; token 2 still
contributes about 20%. Without the √d_k scaling the weights would be
sharper — about 0.4223, 0.1554, 0.4223 — and with realistic d_k = 64 the
unscaled scores would be roughly 8× larger, saturating the softmax.

```csharp
// Scaled dot-product attention for one query over n keys/values.
static double[] Attend(double[] q, double[][] keys, double[][] values)
{
    int n = keys.Length, d = q.Length;
    var scores = new double[n];
    for (int j = 0; j < n; j++)
    {
        double dot = 0;
        for (int i = 0; i < d; i++) dot += q[i] * keys[j][i];
        scores[j] = dot / Math.Sqrt(d);
    }
    double max = scores.Max();
    double sum = scores.Sum(s => Math.Exp(s - max));
    var output = new double[values[0].Length];
    for (int j = 0; j < n; j++)
    {
        double w = Math.Exp(scores[j] - max) / sum; // softmax weight
        for (int i = 0; i < output.Length; i++) output[i] += w * values[j][i];
    }
    return output;
}
```

## Complexity and Pitfalls

For a sequence of length n and dimension d, attention costs O(n²·d) time
and O(n²) memory for the score matrix — quadratic in sequence length,
which is why long-context models need special tricks. Pitfalls: forgetting
the √d_k scale; forgetting the causal mask in decoder models, which leaks
future tokens into training and inflates validation scores; and numerical
overflow in softmax if the max score is not subtracted before
exponentiating, as done in the code above.

## Key Takeaways

- Attention = softmax(QKᵀ / √d_k) · V: content-based weights over values.
- In the example, scores 0.7071 / 0 / 0.7071 give weights about
  0.4011 / 0.1978 / 0.4011 and output ≈ [8.0222, 5.9889].
- The √d_k scale keeps softmax out of saturated, low-gradient regions.
- Cost is O(n²·d); sequence length is the bottleneck.
