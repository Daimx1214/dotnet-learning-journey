# Backpropagation

Backpropagation is how neural networks learn: it applies the chain rule of
calculus backwards through the network to compute, for every weight, how
much a small change in that weight would change the loss. Doing this
naively weight-by-weight would need one forward pass per weight; backprop
gets all gradients in a single backward pass by reusing intermediate
derivatives, which is what makes training large networks feasible at all.

## How It Works

A forward pass computes each layer's pre-activation z and activation
a = f(z), caching them. The backward pass starts from dL/da at the output
and propagates an error signal δ = dL/dz layer by layer: δ for a layer is
the next layer's δ, multiplied by the connecting weights, multiplied by
the local derivative f′(z). Each weight's gradient is then
δ · (input activation feeding that weight), and each bias gradient is δ
itself. Finally gradient descent steps every parameter against its
gradient: w ← w − lr · dL/dw.

## Worked Example

A tiny network: one input x = 1.0, one sigmoid hidden unit
(w1 = 0.8, b1 = 0.1), one sigmoid output unit (w2 = 1.2, b2 = −0.3),
target y = 1, loss L = ½(ŷ − y)².

Forward pass:

- z1 = 0.8·1.0 + 0.1 = 0.9, h = σ(0.9) ≈ 0.710950
- z2 = 1.2·0.710950 − 0.3 ≈ 0.553139, ŷ = σ(z2) ≈ 0.634864
- L = ½(0.634864 − 1)² ≈ 0.066662

Backward pass, using σ′(z) = σ(z)(1 − σ(z)):

- dL/dŷ = ŷ − y ≈ −0.365136; ŷ(1 − ŷ) ≈ 0.231812
- δ2 = −0.365136 · 0.231812 ≈ −0.084643
- dL/dw2 = δ2·h ≈ −0.060177; dL/db2 = δ2 ≈ −0.084643
- dL/dh = δ2·w2 ≈ −0.101571; h(1 − h) ≈ 0.205500
- δ1 = −0.101571 · 0.205500 ≈ −0.020873
- dL/dw1 = δ1·x ≈ −0.020873; dL/db1 = δ1 ≈ −0.020873

These analytic gradients match central finite differences
(L(θ+ε) − L(θ−ε)) / 2ε with ε = 1e-5 to all printed digits — the standard
gradient check. One gradient-descent step with lr = 0.5 moves w2 from 1.2
to about 1.230088 and w1 from 0.8 to about 0.810436 (both increase, since
the gradients are negative and the output must rise toward y = 1), and the
loss drops from 0.066662 to about 0.061006.

```csharp
static double Sigmoid(double z) => 1.0 / (1.0 + Math.Exp(-z));

// Forward + backward for the 1-1-1 sigmoid network above.
double x = 1.0, w1 = 0.8, b1 = 0.1, w2 = 1.2, b2 = -0.3, y = 1.0;
double h = Sigmoid(w1 * x + b1);          // ≈ 0.710950
double yHat = Sigmoid(w2 * h + b2);       // ≈ 0.634864
double delta2 = (yHat - y) * yHat * (1 - yHat);   // ≈ -0.084643
double gradW2 = delta2 * h;               // ≈ -0.060177
double delta1 = delta2 * w2 * h * (1 - h);        // ≈ -0.020873
double gradW1 = delta1 * x;               // ≈ -0.020873
```

## Complexity and Pitfalls

Backprop costs roughly the same as a forward pass — O(number of weights) —
instead of one forward pass per weight for finite differences. Pitfalls:
forgetting that activations must be cached from the forward pass;
sign errors in δ; and vanishing gradients, visible above already: the
error signal shrank from −0.084643 at the output to −0.020873 one layer
back, because each sigmoid derivative is at most 0.25. Deep sigmoid
networks multiply many such small factors, so early layers barely learn —
one reason ReLU-style activations dominate hidden layers.

## Key Takeaways

- Backprop is the chain rule organized backwards: δ signals flow from
  output to input, and each weight gradient is δ times its input.
- In the example, δ2 ≈ −0.084643 and δ1 ≈ −0.020873; finite differences
  confirm every gradient.
- One lr = 0.5 step cuts the loss from 0.066662 to about 0.061006.
- Sigmoid derivatives (max 0.25) shrink δ each layer — the vanishing
  gradient problem in miniature.
