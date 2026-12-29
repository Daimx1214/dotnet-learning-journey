# Rotary Position Embeddings (RoPE)

Attention on its own is order-blind: shuffling the input tokens shuffles the
outputs the same way, so the model needs position information injected somehow.
Rotary Position Embeddings (RoPE), used by LLaMA and most modern open models,
inject position by rotating each query and key vector by an angle proportional
to its position. The rotation is applied to pairs of dimensions, each pair
rotating at a different frequency, like the hands of many clocks. The elegant
payoff: the dot product between a query at position m and a key at position n
ends up depending only on the relative distance m - n, even though each vector
was rotated by its absolute position.

## How It Works

Split a head vector of dimension d into d/2 pairs. Pair i gets a base frequency
theta_i = 10000^(-2i/d): pair 0 rotates fastest (theta = 1 radian per step),
later pairs rotate slower and slower, so low pairs capture fine local order and
high pairs capture long-range position. At position m, pair i is rotated by the
angle m * theta_i using a plain 2D rotation matrix. RoPE is applied only to
queries and keys, never to values, because position should affect where a token
looks, not what it carries. No learned parameters are added, and the scheme
extrapolates more gracefully to longer contexts than learned absolute embeddings,
especially with frequency-scaling tricks such as NTK-aware scaling or YaRN.

## Worked Example

Let d = 128. The pair frequencies are theta_0 = 1.0, theta_1 = 0.866,
theta_32 = 0.01, and theta_63 = 0.000115 — a spread of nearly four orders of
magnitude. Now rotate the pair (1, 0) by angle 0.5 radians: it becomes
(cos 0.5, sin 0.5) = (0.878, 0.479), same length, just turned.

For the relative property, take pair 0 (theta = 1) with query = key = (1, 0).
A query at position m = 3 dotted with a key at n = 1 gives cos((3 - 1) x 1) =
cos 2 = -0.416. Move both two steps later, m = 5 and n = 3, and the dot
product is again cos 2 = -0.416 — only the gap of 2 matters, not where in the
sequence the pair sits.

```csharp
// Rotate one 2D pair of a query/key vector by angle = position * theta.
static (double, double) RotatePair(double x0, double x1, double angle)
{
    double c = Math.Cos(angle), s = Math.Sin(angle);
    return (x0 * c - x1 * s, x0 * s + x1 * c);
}

// RotatePair(1, 0, 0.5) -> (0.878, 0.479)
// Dot of positions 3 and 1 (theta = 1) -> cos(2) = -0.416,
// same as positions 5 and 3: only the relative distance counts.
```

## Complexity and Pitfalls

RoPE costs O(d) elementwise work per query/key — negligible next to attention —
and adds zero parameters. Pitfalls: applying it to values as well (breaks the
design and hurts quality); training at one context length and naively running
far beyond it, where unseen rotation angles degrade attention unless the
frequencies are rescaled; and mixing up the pairing convention (interleaved
pairs vs half-split), which silently corrupts results when loading weights.

## Key Takeaways

- RoPE encodes position by rotating query/key dimension pairs, each pair at its
  own frequency theta_i = 10000^(-2i/d).
- Dot products depend only on relative distance m - n, giving relative-position
  behavior from absolute rotations.
- No learned parameters; values are left unrotated.
- Context extension works by rescaling the rotation frequencies.
