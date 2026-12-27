# Tanh Activation

The hyperbolic tangent, tanh, squashes any real input into the range
(-1, 1). Before ReLU took over, tanh was the standard hidden-layer
activation, and it still appears where bounded, zero-centered outputs
matter — most notably inside RNNs and LSTMs, where it keeps the hidden
state from exploding as it is fed back step after step.

## How It Works

tanh(x) = (e^x − e^−x) / (e^x + e^−x), equivalently 2·sigmoid(2x) − 1.
It is an S-shaped curve through the origin: tanh(0) = 0, and it saturates
toward +1 for large positive x and −1 for large negative x. Its
derivative has the tidy form 1 − tanh²(x), peaking at 1 when x = 0 and
shrinking toward 0 in the saturated tails. Two properties distinguish it
from sigmoid: outputs are zero-centered (negative inputs give negative
outputs), which makes gradient updates better conditioned, and its
derivative peak of 1 is four times sigmoid's 0.25, so gradients shrink
more slowly through layers — though they still vanish in the tails,
which is why deep feed-forward networks moved to ReLU.

## Worked Example

Values of tanh and its derivative 1 − tanh²(x):

- tanh(0) = 0, derivative 1.0 — the steepest point.
- tanh(0.5) ≈ 0.4621, derivative ≈ 0.7864.
- tanh(1) ≈ 0.7616, derivative ≈ 0.4200.
- tanh(2) ≈ 0.9640, derivative ≈ 0.0707 — already saturating.
- tanh(3) ≈ 0.9951, derivative ≈ 0.0099 — gradient nearly gone.
- tanh(−1) ≈ −0.7616: the function is odd, tanh(−x) = −tanh(x).

A neuron whose pre-activation is z = 0.8 outputs tanh(0.8) ≈ 0.6640, and
backpropagation multiplies the incoming gradient by 1 − 0.6640² ≈ 0.5591.
If instead z = 3, the output barely changes (0.9951) but only about 1%
of the gradient survives — the unit is saturated and learns very slowly.

```csharp
// tanh activation and derivative. Math.Tanh is built into .NET.
static double Tanh(double x) => Math.Tanh(x);

// Derivative expressed through the output y = tanh(x): 1 - y^2.
// During backprop you already have y, so no exp() call is needed.
static double TanhDerivativeFromOutput(double y) => 1.0 - y * y;

static double[] ApplyTanh(double[] z)
{
    var a = new double[z.Length];
    for (int i = 0; i < z.Length; i++) a[i] = Math.Tanh(z[i]);
    return a;
}
```

## Complexity and Pitfalls

Cost is O(n) per layer, but each element needs an exponential (or a
hardware tanh), so it is noticeably more expensive than ReLU's single
comparison. The big pitfall is saturation: once |z| exceeds about 2, the
derivative drops below 0.07 and learning nearly stops for that unit, so
inputs and weights must be scaled to keep pre-activations near zero —
one reason careful initialization mattered so much in the tanh era. In
recurrent networks the bounded output is a feature, not a bug: the
hidden state can never exceed magnitude 1 per unit, which prevents
runaway values over long sequences even though gradients can still
vanish over time.

## Key Takeaways

- tanh(x) maps reals to (-1, 1), is zero-centered, and has derivative
  1 − tanh²(x), peaking at 1 for x = 0.
- tanh(0.8) ≈ 0.6640 with derivative ≈ 0.5591; by x = 3 the derivative
  is only ≈ 0.0099 — saturation kills the gradient.
- Zero-centered outputs beat sigmoid for optimization; bounded outputs
  suit RNN/LSTM hidden states.
- For deep feed-forward nets, ReLU usually trains faster.
