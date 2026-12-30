# Neural Scaling Laws and Compute-Optimal Training (Chinchilla)

If you have a fixed compute budget for training a language model, how should
you split it between a bigger model and more training data? Scaling laws
answer this empirically: validation loss follows smooth power laws in model
size, dataset size, and compute, so the trade-off can be computed before
spending the budget. The best-known result is the Chinchilla finding that
compute-optimal training uses roughly **20 tokens per parameter** — earlier
models were heavily undertrained for their size.

## How It Works

- Training compute is approximated as `C ≈ 6·N·D`, where `N` is the parameter
  count and `D` is the number of training tokens. (Roughly 2 FLOPs per
  parameter per token for the forward pass, 4 for the backward pass.)
- Loss decreases as a power law in each of `N` and `D` with diminishing
  returns: doubling either one alone gives a smaller and smaller improvement,
  and neither helps much if the other is starved. A huge model trained on
  little data and a tiny model trained forever both waste compute.
- For a fixed budget `C`, there is an optimal split. Chinchilla's fits put
  that optimum near `D ≈ 20·N` tokens, and — importantly — when the budget
  grows, `N` and `D` should grow at roughly the same rate. Doubling compute
  means multiplying both model size and data by about sqrt(2) ≈ 1.41, not
  doubling the model alone.
- Scaling laws are fitted, not derived: they hold over the range measured,
  for a given architecture, data mix, and recipe. Extrapolating far outside
  that range, or to a different data quality, is where predictions break.
- Compute-optimal for *training* is not the same as optimal overall: if the
  model will serve billions of inference requests, training a smaller model
  longer (past the Chinchilla point) can be cheaper end-to-end.

## Worked Example

Suppose the budget is `C = 1×10²¹` FLOPs. Using `C = 6·N·D` with the
Chinchilla ratio `D = 20·N`:

```
C = 6 × N × 20N = 120·N²
N = sqrt(1×10²¹ / 120) = sqrt(8.33×10¹⁸) ≈ 2.89×10⁹ parameters  (~2.9B)
D = 20 × N ≈ 5.77×10¹⁰ tokens                                    (~57.7B)
Check: 6 × 2.89×10⁹ × 5.77×10¹⁰ = 1.0×10²¹ FLOPs ✓
```

Sanity check at a familiar scale: a 70B model at 20 tokens/parameter needs
20 × 70×10⁹ = **1.4 trillion tokens**, costing
6 × 70×10⁹ × 1.4×10¹² ≈ **5.9×10²³ FLOPs**. And if the budget doubles from
1×10²¹ to 2×10²¹, the compute-optimal model grows only by sqrt(2): from
2.89B to about 4.1B parameters, with tokens rising from 57.7B to about
81.6B — not a 5.8B model on the same data.

## Code Sketch

```csharp
// Compute-optimal split of a FLOP budget using C = 6*N*D and D = 20*N.
(double Params, double Tokens) ChinchillaSplit(double flops)
{
    double n = Math.Sqrt(flops / 120.0);   // C = 6*N*(20N) = 120*N^2
    double d = 20.0 * n;
    return (n, d);
}

var (n, d) = ChinchillaSplit(1e21);
Console.WriteLine($"Model: {n / 1e9:F2}B params, Data: {d / 1e9:F1}B tokens");
Console.WriteLine($"Check: 6*N*D = {6 * n * d:E2} FLOPs");
// Model: 2.89B params, Data: 57.7B tokens
// Check: 6*N*D = 1.00E+21 FLOPs
```

## Key Takeaways

- Loss follows power laws in parameters, data, and compute, which makes the
  model-size vs data trade-off computable before training.
- Training compute is about `6·N·D` FLOPs; the Chinchilla optimum sits near
  20 tokens per parameter, with `N` and `D` growing together as budget rises.
- Undertrained big models waste compute: for a fixed budget, a smaller model
  trained on more data reaches lower loss.
- The laws are empirical fits for a recipe and data mix — and inference cost
  can justify training past the compute-optimal point.
