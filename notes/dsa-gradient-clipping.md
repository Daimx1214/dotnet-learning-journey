# Gradient Clipping

Gradient clipping caps how large a gradient step can be during training.
It guards against exploding gradients, where backpropagation through many
layers (especially in recurrent networks and Transformers) multiplies
gradients into huge values, so one update throws the weights far away and
the loss spikes or becomes NaN. Clipping keeps the update direction useful
while bounding its size, making training far more stable.

## How It Works

There are two common forms. **Clipping by norm** computes the global L2
norm of all gradients, ‖g‖. If it exceeds a threshold c, every gradient
is scaled by c / ‖g‖, so the direction is preserved exactly and only the
length shrinks. **Clipping by value** clamps each gradient component
independently into [−c, c]; this is simpler but distorts the direction,
because large components shrink proportionally more than small ones.
Norm clipping is the usual default (for example c = 1.0 in many
Transformer recipes). Clipping happens after computing gradients and
before the optimizer step, and it interacts with the learning rate: the
effective maximum step is roughly learning rate × c.

## Worked Example

Suppose a layer's gradient is g = [3, 4] and the norm threshold is
c = 2.5.

- Norm: ‖g‖ = √(3² + 4²) = √25 = 5.0, which exceeds 2.5.
- Scale factor: c / ‖g‖ = 2.5 / 5.0 = 0.5.
- Clipped gradient: 0.5 · [3, 4] = [1.5, 2.0], whose norm is
  √(2.25 + 4) = √6.25 = 2.5, exactly the threshold.

The direction is unchanged (the ratio 3:4 is preserved as 1.5:2.0); only
the step size is halved. By contrast, value clipping g = [−5, 0.5, 2]
into [−1, 1] gives [−1, 0.5, 1]: the middle component is untouched while
the others are cut hard, so the direction rotates. If ‖g‖ were already
below c, norm clipping would leave the gradient completely unchanged —
it only intervenes on unusually large steps.

```csharp
// Clip a gradient vector by global norm; returns the (possibly scaled) copy.
static double[] ClipByNorm(double[] grad, double maxNorm)
{
    double norm = Math.Sqrt(grad.Sum(x => x * x));
    if (norm <= maxNorm) return grad;          // nothing to do
    double scale = maxNorm / norm;
    return grad.Select(x => x * scale).ToArray();
}

// ClipByNorm(new[] { 3.0, 4.0 }, 2.5) -> [1.5, 2.0]
// Value clipping instead: grad.Select(x => Math.Clamp(x, -c, c))
```

## Complexity and Pitfalls

Clipping is O(n) in the number of parameters — negligible next to the
backward pass. Pitfalls: setting c too small slows learning and can bias
training toward small-gradient directions; setting it too large makes it
a no-op. Clip the global norm across all parameters, not per-layer norms
with the same c, unless that is deliberate. Also, clipping fixes the
symptom, not the cause — persistent explosions may signal a too-high
learning rate or bad initialization. Logging the pre-clip norm is a good
health check: occasional spikes are normal, constant clipping is not.

## Key Takeaways

- Norm clipping scales g by c / ‖g‖ when ‖g‖ > c, preserving direction.
- Example: [3, 4] has norm 5.0; with c = 2.5 it becomes [1.5, 2.0].
- Value clipping clamps each component but distorts the direction.
- It prevents loss spikes from exploding gradients, especially in RNNs
  and Transformers; typical thresholds are around 1.0.
