# Residual Connections

A residual (skip) connection adds a sub-layer's input directly to its output: y =
x + F(x). Introduced by ResNet for image networks, it is what makes very deep
Transformers trainable — every attention and feed-forward sub-layer is wrapped in
one. The sub-layer only has to learn a correction to its input, and if it has
nothing useful to add, it can learn F(x) ≈ 0 and pass x through unchanged.

## How It Works

Two effects matter. First, the identity path gives gradients a shortcut: dL/dx =
dL/dy x (1 + dF/dx), so even if the sub-layer's own gradient dF/dx is tiny, the
"+1" term carries the gradient back undiminished. Without the skip, gradients
multiply through every layer and can vanish or explode exponentially with depth.
Second, the network becomes an ensemble of paths of different lengths, and each
block refines a shared "residual stream" rather than replacing the representation
outright. The one hard requirement is shape: x and F(x) must have the same width,
which is why every Transformer sub-layer outputs the model width d.

## Worked Example

Forward pass: if x = [1, -1] and the sub-layer computes F(x) = [0.5, 0.5], the
output is y = [1.5, -0.5] — a nudge, not a replacement.

Backward pass, scalar version: suppose the upstream gradient is dL/dy = 2 and the
sub-layer's local gradient is dF/dx = 0.01.

- Without a residual: dL/dx = 2 x 0.01 = 0.02 — nearly vanished.
- With a residual: dL/dx = 2 x (1 + 0.01) = 2.02 — essentially intact.

Chain many blocks and the difference compounds: the identity term keeps a clean
gradient highway from the loss back to the first layer.

```csharp
// Residual add: output = input + sub-layer correction.
static double[] ResidualAdd(double[] x, double[] correction)
{
    if (x.Length != correction.Length)
        throw new ArgumentException("Widths must match.");
    return x.Zip(correction, (a, b) => a + b).ToArray();
}

// ResidualAdd([1, -1], [0.5, 0.5]) -> [1.5, -0.5]
```

## Complexity and Pitfalls

The add itself is O(d) per token and nearly free, though keeping x alive while F
computes costs some activation memory. Pitfalls: mismatched widths need a
projection on the skip path (common in ResNets, avoided in Transformers by fixing
the width); very deep residual streams can grow in magnitude, which is one reason
layer normalization placement matters; and removing residuals to "simplify" a
model usually makes deep stacks untrainable rather than merely worse.

## Key Takeaways

- y = x + F(x): sub-layers learn corrections to a shared residual stream, and can
  default to identity.
- Gradient dL/dx = dL/dy x (1 + dF/dx) keeps an undiminished path back through
  depth.
- Example: upstream gradient 2 with dF/dx = 0.01 gives 0.02 without a skip, but
  2.02 with one.
- Input and output widths must match for the add to work.
