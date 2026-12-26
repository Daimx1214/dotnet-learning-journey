# Batch Normalization

Batch normalization (BatchNorm) normalizes each feature across the
mini-batch during training, then rescales it with learned parameters. It
keeps activation distributions stable as earlier layers change during
training, which allows much higher learning rates, faster convergence, and
some regularization as a side effect of batch noise. It is a standard
component in convolutional networks and many other architectures.

## How It Works

For one feature with batch values x₁…x_m:

- μ = mean of the batch; σ² = population variance of the batch
- x̂ᵢ = (xᵢ − μ) / √(σ² + ε), with ε ≈ 1e-5 for numerical stability
- yᵢ = γ·x̂ᵢ + β, where γ (scale) and β (shift) are learned

The γ/β step matters: pure normalization would force every feature to mean
0 and variance 1, which may not be what the next layer wants; γ and β let
the network undo the normalization if that is optimal, so BatchNorm can
only help representationally. During training the layer also maintains
running averages of μ and σ² (momentum typically 0.1). At inference there
is no batch, so those frozen running statistics are used instead, making
each prediction independent of whatever else is in the batch.

## Worked Example

One feature over a batch of four: [2, 4, 4, 6], with γ = 2, β = 1,
ε = 1e-5.

μ = (2 + 4 + 4 + 6) / 4 = 4.
σ² = ((−2)² + 0² + 0² + 2²) / 4 = 8 / 4 = 2, so √(σ² + ε) ≈ 1.414217.

Normalized values x̂ = (x − 4) / 1.414217:
[−1.414210, 0, 0, 1.414210] — mean 0, variance ≈ 1, as promised.

After scale and shift, y = 2·x̂ + 1:
[−1.828420, 1, 1, 3.828420].

Running statistics update with momentum 0.1, starting from running mean
3.8 and running variance 1.9:
running mean ← 0.9·3.8 + 0.1·4 = 3.82;
running variance ← 0.9·1.9 + 0.1·2 = 1.91.

At inference, a single input x = 6 is normalized with the frozen
statistics: x̂ = (6 − 3.82) / √(1.91 + 1e-5) ≈ 1.577389, and
y = 2·1.577389 + 1 ≈ 4.154777 — no dependence on other examples.

```csharp
// BatchNorm forward for one feature across a mini-batch (training).
static double[] BatchNorm(double[] batch, double gamma, double beta)
{
    double mean = batch.Average();
    double variance = batch.Average(x => (x - mean) * (x - mean));
    double denom = Math.Sqrt(variance + 1e-5);
    return batch.Select(x => gamma * (x - mean) / denom + beta).ToArray();
}
// BatchNorm([2, 4, 4, 6], gamma: 2, beta: 1)
//   ≈ [-1.828420, 1, 1, 3.828420]
```

## When to Use and Pitfalls

Use BatchNorm in CNNs and MLPs with reasonably sized batches (32+ is
comfortable). Pitfalls: tiny batches give noisy μ/σ² estimates and can
hurt badly — LayerNorm or GroupNorm are better there, and Transformers use
LayerNorm for this reason; train/test mismatch if running statistics are
stale or the data distribution shifts; accidentally leaving the layer in
training mode at inference, which leaks batch information into predictions;
and placing it carelessly relative to the activation function — the
original paper puts it before the nonlinearity, though both orders appear
in practice.

## Key Takeaways

- BatchNorm: normalize per feature over the batch, then apply learned
  γ·x̂ + β so the network can rescale freely.
- Batch [2, 4, 4, 6] has μ = 4, σ² = 2, normalized values
  [−1.414210, 0, 0, 1.414210], and outputs [−1.828420, 1, 1, 3.828420]
  with γ = 2, β = 1.
- Inference uses frozen running statistics (here mean 3.82, variance
  1.91), so x = 6 maps to about 4.154777 on its own.
- Needs decent batch sizes; prefer LayerNorm for small batches and
  sequence models.
