# Dropout Regularization

Dropout is a simple, powerful regularizer for neural networks: during
training, each activation is randomly switched off with probability p, so
the network cannot rely on any single neuron and is forced to spread what
it learns across redundant pathways. It can be read as training an
exponential ensemble of thinned sub-networks that share weights, then
averaging them at test time. It is most useful in large fully connected
layers that would otherwise memorize the training set.

## How It Works

In the modern "inverted" form, training multiplies each activation x by a
Bernoulli mask (keep with probability q = 1 − p) and scales survivors by
1/q:

y = mask · x / q, where mask ∈ {0, 1} with P(mask = 1) = q.

The scaling keeps the expected value unchanged:
E[y] = q·(x/q) + (1 − q)·0 = x. Because the expectation already matches,
inference needs no adjustment at all — dropout is simply switched off and
y = x. (The original formulation scaled at test time instead; inverted
dropout moved the scaling into training so inference is a plain forward
pass.) The price of the randomness is variance:
Var(y) = x²·p/q, which grows as p increases.

## Worked Example

Take activations [2, 4, 6, 8] with p = 0.5 (q = 0.5, scale 1/q = 2) and a
sampled mask [1, 0, 1, 0]. The training output is
[2·2, 0, 6·2, 0] = [4, 0, 12, 0]. Half the units are gone, the survivors
are doubled, and the expected value of each output over random masks is
still the original activation.

Check the expectation math for a single activation x = 4:

- p = 0.5: y is 8 with probability 0.5 and 0 otherwise.
  E[y] = 0.5·8 = 4 = x. E[y²] = 0.5·64 = 32, so Var(y) = 32 − 16 = 16,
  matching x²·p/q = 16·0.5/0.5 = 16.
- p = 0.2 (q = 0.8, scale 1.25): y is 5 with probability 0.8 and 0
  otherwise. E[y] = 0.8·5 = 4 = x. E[y²] = 0.8·25 = 20, so
  Var(y) = 20 − 16 = 4, matching x²·p/q = 16·0.2/0.8 = 4.

Same mean, but p = 0.5 injects 4× the variance of p = 0.2 — stronger
regularization, noisier training. At inference both cases just pass
x = 4 through unchanged.

```csharp
// Inverted dropout for one activation during training.
static double Dropout(double x, double p, Random rng)
{
    double q = 1.0 - p;                    // keep probability
    return rng.NextDouble() < q ? x / q : 0.0;
}
// p = 0.5: x = 4 becomes 8 or 0, E = 4, Var = 16.
// p = 0.2: x = 4 becomes 5 or 0, E = 4, Var = 4.
// Inference: return x unchanged.
```

## When to Use and Pitfalls

Typical rates: p = 0.5 on large hidden fully connected layers, p = 0.1–0.3
near inputs or in Transformers. Pitfalls: leaving dropout on at inference,
which makes predictions random and usually worse; applying it where
activations are already sparse or the model is small, where it just
underfits; combining heavy dropout with batch normalization without care,
since dropout shifts activation variance between train and test
("variance shift"); and forgetting that dropout needs more training epochs
to converge because each step trains a different sub-network.

## Key Takeaways

- Inverted dropout: keep with probability q = 1 − p, scale survivors by
  1/q during training; inference is the identity.
- E[y] = x exactly, so train and test activations match in expectation.
- Variance is x²·p/q: for x = 4, Var is 16 at p = 0.5 but only 4 at
  p = 0.2.
- It regularizes by preventing co-adaptation — an ensemble effect — at
  the cost of noisier, longer training.
