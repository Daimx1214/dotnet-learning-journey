# KL Divergence

The Kullback-Leibler (KL) divergence measures how much worse a distribution Q
is at describing data that actually follows distribution P. It is the extra
average number of bits per symbol you waste when you encode P-distributed data
with a code optimized for Q. That idea sits inside cross-entropy loss for
training classifiers, variational autoencoders, reinforcement learning trust
regions, and model comparison generally: minimizing KL divergence to the true
distribution is what "fitting a model" means.

## How It Works

KL(P || Q) = Σ pᵢ · log₂(pᵢ / qᵢ), summed over outcomes, in bits with log₂
(nats with ln). It is always at least 0, and equals 0 only when P = Q. It is
not a distance: it is asymmetric, KL(P || Q) ≠ KL(Q || P), and it does not
obey the triangle inequality. The direction matters in practice. KL(P || Q)
punishes Q heavily for assigning near-zero probability where P has mass
("zero-avoiding" for Q's zeros is impossible, so Q must cover P), while
KL(Q || P) lets Q concentrate on one mode of P and ignore the rest
(mode-seeking). Cross-entropy decomposes as H(P, Q) = H(P) + KL(P || Q), so
since H(P) is fixed by the data, minimizing cross-entropy loss is the same as
minimizing KL(P || Q).

## Worked Example

Let P = [0.5, 0.5] (a fair coin) and Q = [0.9, 0.1] (a model that thinks
heads is very likely). Then
KL(P || Q) = 0.5·log₂(0.5/0.9) + 0.5·log₂(0.5/0.1)
= 0.5·(-0.848) + 0.5·(2.322) ≈ -0.424 + 1.161 ≈ 0.737 bits. Encoding fair
flips with the biased code wastes about 0.74 extra bits per flip, mostly
because tails, which Q thinks are rare, get a long codeword half the time.
The reverse direction is KL(Q || P) = 0.9·log₂(0.9/0.5) + 0.1·log₂(0.1/0.5)
≈ 0.531 bits, which also equals 1 - H(Q) = 1 - 0.469. Same pair of
distributions, different numbers: 0.737 versus 0.531. That asymmetry is the
single most important fact about KL divergence.

```csharp
// KL(P || Q) in bits. Throws if Q assigns 0 where P has mass.
static double KlDivergence(double[] p, double[] q)
{
    double sum = 0;
    for (int i = 0; i < p.Length; i++)
    {
        if (p[i] == 0) continue;          // 0 * log(0 / q) = 0
        if (q[i] == 0) return double.PositiveInfinity;
        sum += p[i] * Math.Log2(p[i] / q[i]);
    }
    return sum;
}
// KlDivergence([0.5, 0.5], [0.9, 0.1]) ≈ 0.737
// KlDivergence([0.9, 0.1], [0.5, 0.5]) ≈ 0.531
```

## Complexity and Pitfalls

The computation is O(n) over outcomes; the subtleties are conceptual. If Q
assigns probability 0 to an outcome P allows, KL(P || Q) is infinite, so
models smooth their outputs (label smoothing, epsilon floors) to avoid it.
Estimating KL from samples is noisy and biased, especially in the tails.
Choosing the direction wrongly changes behaviour qualitatively, as the
mode-covering versus mode-seeking distinction shows. When a symmetric measure
is truly needed, Jensen-Shannon divergence averages both directions against
the midpoint distribution and is bounded between 0 and 1 bit.

## Key Takeaways

- KL(P || Q) = Σ pᵢ log₂(pᵢ/qᵢ) is the extra bits wasted encoding P-data with
  a Q-code; it is non-negative and zero only when P = Q.
- It is asymmetric: for P = [0.5, 0.5], Q = [0.9, 0.1], KL(P || Q) ≈ 0.737
  bits but KL(Q || P) ≈ 0.531 bits.
- Cross-entropy = entropy + KL, so training with cross-entropy minimizes
  KL(data || model).
- Guard against zeros in Q, and pick the direction deliberately:
  mode-covering versus mode-seeking.
