# Softmax Function

The softmax function turns a vector of raw scores (logits) into a probability
distribution: every output is positive and they sum to 1. It is the standard
final layer of multi-class classifiers and the weighting mechanism inside
transformer attention, where it decides how much each token attends to every
other. The name comes from it being a smooth ("soft") version of argmax: the
largest logit gets the largest probability, but the others are not forced to
zero.

## How It Works

For logits z₁, …, zₙ, softmax gives pᵢ = e^(zᵢ) / Σⱼ e^(zⱼ). Exponentiating
makes everything positive and amplifies differences: a logit lead of 1 means
e ≈ 2.72 times the probability, a lead of 2 means about 7.39 times. Softmax
is shift-invariant: adding the same constant to every logit changes nothing,
because the factor cancels between numerator and denominator. That property is
the key to a stable implementation: subtract the maximum logit before
exponentiating, so the largest exponent is e⁰ = 1 and overflow is impossible.
A temperature T divides the logits first, pᵢ ∝ e^(zᵢ/T): T below 1 sharpens
toward argmax, T above 1 flattens toward uniform. Paired with cross-entropy
loss, the gradient with respect to the logits simplifies beautifully to
p - y, predicted probabilities minus the one-hot label.

## Worked Example

Take logits z = [2, 1, 0]. The exponentials are e² ≈ 7.389, e¹ ≈ 2.718, and
e⁰ = 1, summing to about 11.107. Dividing gives
p ≈ [7.389/11.107, 2.718/11.107, 1/11.107] ≈ [0.665, 0.245, 0.090], which
sums to 1. The top class takes two thirds of the probability; each step down
in logit divides the probability by e, and indeed 0.665 / 0.245 ≈ 2.72 and
0.245 / 0.090 ≈ 2.72. Shift invariance check: logits [102, 101, 100] give
exactly the same probabilities, but computing e¹⁰² directly would overflow a
float and nearly overflow a double, while subtracting the max first reduces
the problem to the [2, 1, 0] case. With temperature T = 2 the logits become
[1, 0.5, 0] and the distribution flattens; with T = 0.5 they become [4, 2, 0]
and it sharpens toward the first class.

```csharp
// Numerically stable softmax: subtract the max logit first.
static double[] Softmax(double[] logits, double temperature = 1.0)
{
    double max = logits.Max() / temperature;
    var exps = logits.Select(z => Math.Exp(z / temperature - max)).ToArray();
    double sum = exps.Sum();
    return exps.Select(e => e / sum).ToArray();
}
// Softmax([2, 1, 0]) ≈ [0.665, 0.245, 0.090]
// Softmax([102, 101, 100]) gives the identical result, no overflow
```

## Complexity and Pitfalls

Softmax is O(n) in the number of classes, trivial next to the network that
produced the logits. The classic pitfall is overflow from exponentiating
large logits, fixed by the max-subtraction trick; underflow to zero for very
negative logits is harmless. A subtler issue is overconfidence: trained
networks often output probabilities near 1 even when wrong, so the outputs
are not automatically well-calibrated probabilities. Softmax also forces
classes to compete for a fixed probability budget, which is wrong for
multi-label problems; there, independent sigmoids are the right tool.

## Key Takeaways

- Softmax maps logits to probabilities via pᵢ = e^(zᵢ) / Σ e^(zⱼ); a logit
  gap of 1 multiplies probability by e.
- Logits [2, 1, 0] give p ≈ [0.665, 0.245, 0.090].
- Always subtract the maximum logit before exponentiating; shift invariance
  makes this exact and prevents overflow.
- Temperature controls sharpness, and cross-entropy training gives the simple
  gradient p - y.
