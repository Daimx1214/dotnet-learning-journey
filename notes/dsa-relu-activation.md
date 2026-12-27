# ReLU Activation

The Rectified Linear Unit (ReLU) is the default activation function in
modern neural networks, especially convolutional ones. It is almost
embarrassingly simple — output the input if it is positive, otherwise
output zero — yet this one kink is what lets deep networks train at all.
Without a nonlinearity between layers, stacking linear layers collapses
into a single linear map, no matter how many layers you add.

## How It Works

ReLU(x) = max(0, x). Its derivative is 1 for x > 0 and 0 for x < 0
(undefined at exactly 0, where frameworks conventionally use 0). That
derivative of exactly 1 on the active side is the key property: during
backpropagation, gradients pass through active ReLU units unscaled.
Compare sigmoid, whose derivative peaks at 0.25 — through 10 layers the
gradient shrinks by up to 0.25^10 ≈ 9.54e-7, the vanishing gradient
problem that stalled deep networks before ReLU. ReLU is also cheap (one
comparison, no exponentials) and produces sparse activations, since
roughly half the units output exact zeros for symmetric inputs. Variants
fix its weaknesses: Leaky ReLU uses a small slope such as 0.01 for
negative inputs, ELU curves smoothly below zero, and GELU (used in
Transformers) weights the input by a smooth gate.

## Worked Example

Applying ReLU element-wise to pre-activations [-2.5, -0.3, 0, 0.7, 3.2]
gives [0, 0, 0, 0.7, 3.2]: negatives are clipped, positives pass through
unchanged. Leaky ReLU with slope 0.01 would instead map -2.5 to -0.025.

One neuron with weights w = [0.5, -1.2] and bias b = 0.3:

- Input x = [2, 1]: z = 0.5·2 + (-1.2)·1 + 0.3 = 0.1, so ReLU(z) = 0.1.
  The unit is active and gradient flows back to both weights.
- Input x = [1, 2]: z = 0.5·1 + (-1.2)·2 + 0.3 = -1.6, so ReLU(z) = 0.
  The unit is silent for this input and receives no gradient from it.

```csharp
// ReLU and its derivative, applied element-wise over a layer's output.
static double Relu(double x) => Math.Max(0.0, x);

static double ReluDerivative(double x) => x > 0 ? 1.0 : 0.0;

static double[] ApplyRelu(double[] z)
{
    var a = new double[z.Length];
    for (int i = 0; i < z.Length; i++) a[i] = Relu(z[i]);
    return a;
}

// Leaky ReLU keeps a small slope so "dead" units can recover.
static double LeakyRelu(double x, double alpha = 0.01)
    => x > 0 ? x : alpha * x;
```

## Complexity and Pitfalls

Cost is O(n) per layer with a tiny constant — just a max against zero.
The main pitfall is the dying ReLU: if a unit's pre-activation goes
negative for every training example (often after a large gradient update
or a badly negative bias), its gradient is always 0 and it never recovers.
Leaky ReLU, careful initialization (He initialization, designed for
ReLU), and moderate learning rates mitigate this. ReLU output is also
unbounded above, so activations can grow large; normalization layers
such as BatchNorm keep them in check. Finally, ReLU is not
zero-centered — outputs are all ≥ 0, which can slow optimization slightly
compared with tanh in shallow networks.

## Key Takeaways

- ReLU(x) = max(0, x); derivative is 1 when active, 0 when not.
- The unscaled gradient on the active side avoids the vanishing-gradient
  shrinkage (sigmoid: up to 0.25^10 ≈ 9.54e-7 over 10 layers).
- In the example, z = 0.1 passes through as 0.1 while z = -1.6 becomes 0.
- Watch for dying units; Leaky ReLU (slope 0.01: -2.5 → -0.025) is the
  standard fix.
