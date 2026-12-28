# Layer Normalization

Deep networks train poorly when the scale of activations drifts from layer to
layer. Layer normalization (LayerNorm) rescales each token's feature vector to
zero mean and unit variance, then applies a learned per-feature scale gamma and
shift beta so the network can undo the normalization if that helps. It is a
standard part of every Transformer block, unlike batch normalization (see that
note), which normalizes across the batch and behaves awkwardly with variable-
length sequences.

## How It Works

For one token vector x of width d, compute the mean mu and variance sigma^2 over
its d features, then normalize each feature: y_i = gamma_i x (x_i - mu) /
sqrt(sigma^2 + epsilon) + beta_i, where epsilon (about 1e-5) avoids division by
zero. The same gamma and beta are shared across all positions and sequences, so
LayerNorm works identically at training and inference time and with batch size 1.
Placement matters: the original Transformer normalizes after each residual
addition (post-LN), while most modern models normalize before each sub-layer (pre-
LN), which keeps the residual stream cleaner and trains more stably at depth.

## Worked Example

Normalize x = [1, 2, 3, 4] with gamma = 1 and beta = 0:

- Mean mu = (1 + 2 + 3 + 4) / 4 = 2.5.
- Variance = (2.25 + 0.25 + 0.25 + 2.25) / 4 = 5 / 4 = 1.25, so the standard
  deviation is sqrt(1.25) ≈ 1.118.
- Normalized: [(1-2.5)/1.118, (2-2.5)/1.118, (3-2.5)/1.118, (4-2.5)/1.118] ≈
  [-1.3416, -0.4472, 0.4472, 1.3416].

The result has mean 0 and variance 1, while preserving the relative ordering and
spacing of the original features.

```csharp
// LayerNorm over one token vector (gamma = 1, beta = 0).
static double[] LayerNorm(double[] x, double eps = 1e-5)
{
    double mean = x.Average();
    double variance = x.Select(v => (v - mean) * (v - mean)).Average();
    double denom = Math.Sqrt(variance + eps);
    return x.Select(v => (v - mean) / denom).ToArray();
}

// LayerNorm([1, 2, 3, 4]) -> [-1.3416, -0.4472, 0.4472, 1.3416]
```

## Complexity and Pitfalls

Cost is O(d) per token — trivial next to attention. Pitfalls: using the sample
variance (dividing by d - 1) instead of the population variance (d) gives slightly
different numbers than frameworks produce; forgetting epsilon risks NaNs on
constant vectors; and assuming LayerNorm removes the need for careful
initialization — it helps, but very deep post-LN stacks still need warmup, which
is why pre-LN won.

## Key Takeaways

- LayerNorm standardizes each token's features, then applies learned gamma and
  beta per feature.
- Example: [1, 2, 3, 4] has mean 2.5, variance 1.25, and normalizes to about
  [-1.3416, -0.4472, 0.4472, 1.3416].
- No batch statistics, so it behaves the same in training and inference.
- Modern Transformers prefer pre-LN for stable deep training.
