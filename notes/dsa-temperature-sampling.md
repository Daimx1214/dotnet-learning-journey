# Temperature Sampling

Sampling generates text by drawing each next token randomly from the model's
probability distribution instead of always taking the best one. Temperature is the
knob that controls how sharp or flat that distribution is before the draw: divide
every logit by T, then apply softmax (see the softmax note). It is the main
randomness control in most language-model APIs.

## How It Works

With logits z_i, the sampling probability is p_i = exp(z_i / T) / sum_j exp(z_j /
T). At T = 1 the model's own distribution is used unchanged. T below 1 exaggerates
differences, pushing probability toward the top token; as T approaches 0, sampling
becomes greedy decoding. T above 1 flattens the distribution, giving unlikely
tokens a real chance — more diverse, but also more incoherent. Temperature never
changes the ranking of tokens, only how concentrated the probability mass is, so
it combines naturally with top-k and nucleus truncation applied afterwards.

## Worked Example

Logits for three candidate tokens: [2, 1, 0].

- T = 1: exponentials [7.389, 2.718, 1], sum 11.107, probabilities about [0.665,
  0.245, 0.090].
- T = 0.5: scaled logits [4, 2, 0], probabilities about [0.867, 0.117, 0.016] —
  the top token now wins almost always.
- T = 2: scaled logits [1, 0.5, 0], probabilities about [0.506, 0.307, 0.186] —
  the weakest token jumps from 9% to about 19%.

Same ranking in all three cases; only the confidence changes.

```csharp
// Softmax with temperature applied to the logits.
static double[] TemperatureSoftmax(double[] logits, double temperature)
{
    double max = logits.Max() / temperature; // for numerical stability
    double[] exps = logits
        .Select(z => Math.Exp(z / temperature - max))
        .ToArray();
    double sum = exps.Sum();
    return exps.Select(e => e / sum).ToArray();
}

// TemperatureSoftmax([2, 1, 0], 0.5) -> [0.867, 0.117, 0.016]
// TemperatureSoftmax([2, 1, 0], 2.0) -> [0.506, 0.307, 0.186]
```

## Complexity and Pitfalls

Cost is O(vocabulary) per token, negligible beside the forward pass. Pitfalls: T =
0 divides by zero — handle it as greedy instead; very high temperatures produce
fluent-looking nonsense because rare tokens get sampled and then condition
everything after them; and temperature cannot fix a bad distribution, it only
reshapes it. Typical ranges: about 0.2-0.5 for factual or code tasks, 0.7-1.0 for
creative writing.

## Key Takeaways

- Divide logits by T before softmax: T < 1 sharpens, T > 1 flattens, T = 1 is the
  model's own distribution.
- Logits [2, 1, 0] give top-token probability 0.867 at T = 0.5, 0.665 at T = 1,
  and 0.506 at T = 2.
- Ranking never changes; only concentration does.
- Low T for accuracy, higher T for diversity, never exactly 0.
