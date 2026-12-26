# Sigmoid Activation

The sigmoid function squashes any real number into the interval (0, 1),
which makes it the natural output activation for binary classification:
its output reads directly as a probability. It was also the default hidden
activation in early neural networks, until its saturation behavior — flat
tails where gradients almost vanish — pushed hidden layers toward ReLU
and its variants. It remains essential in logistic regression, output
layers, and gating mechanisms such as those in LSTMs.

## How It Works

σ(x) = 1 / (1 + e^(−x)). It is smooth, monotonic, and symmetric:
σ(−x) = 1 − σ(x), with σ(0) = 0.5. Its derivative has the elegant closed
form σ′(x) = σ(x)·(1 − σ(x)), so during backpropagation the derivative is
free once the forward value is known — no exponentials needed. The catch
is in that formula: σ′(x) peaks at 0.25 when x = 0 and shrinks toward 0 in
both tails, so a saturated sigmoid (output near 0 or 1) passes almost no
gradient backward.

## Worked Example

Values of σ and σ′ = σ(1 − σ):

- x = −10 → σ ≈ 0.000045, σ′ ≈ 0.000045
- x = −5 → σ ≈ 0.006693, σ′ ≈ 0.006648
- x = −2 → σ ≈ 0.119203, σ′ ≈ 0.104994
- x = −1 → σ ≈ 0.268941, σ′ ≈ 0.196612
- x = 0 → σ = 0.5, σ′ = 0.25 (the maximum)
- x = 1 → σ ≈ 0.731059, σ′ ≈ 0.196612
- x = 2 → σ ≈ 0.880797, σ′ ≈ 0.104994
- x = 5 → σ ≈ 0.993307, σ′ ≈ 0.006648
- x = 10 → σ ≈ 0.999955, σ′ ≈ 0.000045

Note the symmetry σ(−2) = 1 − σ(2) and equal derivatives at ±x. The
saturation is severe: at x = 5 the neuron is already 99.3% "on" and its
gradient is 0.006648, about 38× smaller than the maximum. Chained through
10 sigmoid layers, even at the best possible operating point the gradient
is multiplied by at most 0.25^10 ≈ 9.54e-7 — the vanishing gradient
problem. This is also why sigmoid outputs are not zero-centered (always
positive), which can slow optimization in hidden layers.

```csharp
static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

// Derivative from the forward value alone: s * (1 - s), max 0.25 at x = 0.
static double SigmoidDerivative(double s) => s * (1.0 - s);

// Sigmoid(2)  ≈ 0.880797, derivative ≈ 0.104994
// Sigmoid(5)  ≈ 0.993307, derivative ≈ 0.006648 (saturated)
// Sigmoid(-5) ≈ 0.006693 = 1 - Sigmoid(5)
```

## When to Use and Pitfalls

Use sigmoid for binary-classification outputs and for gates that must lie
in (0, 1); prefer ReLU-family activations in hidden layers of deep
networks. Pitfalls: pairing sigmoid with squared-error loss, whose
gradient also carries the σ′ factor and stalls when the model is
confidently wrong — cross-entropy cancels σ′ and gives the clean p − y
gradient instead; large-magnitude inputs causing saturation from the very
start if weights are initialized too big; and numerical overflow in
e^(−x) for very negative x in naive implementations (branch on the sign
of x, or rely on the framework's stable version).

## Key Takeaways

- σ(x) = 1 / (1 + e^(−x)) maps ℝ to (0, 1); σ(0) = 0.5, σ(2) ≈ 0.8808.
- σ′(x) = σ(x)(1 − σ(x)), maximum 0.25 at x = 0, near 0 in the tails.
- Saturation kills gradients: σ′(5) ≈ 0.0066, and 10 layers shrink
  gradients by up to 0.25^10 ≈ 9.54e-7.
- Keep sigmoid for outputs and gates; use cross-entropy loss with it.
