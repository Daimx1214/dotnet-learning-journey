# Nucleus Sampling (Top-P)

Nucleus sampling, also called top-p sampling, truncates the next-token
distribution adaptively: sort tokens by probability descending and keep the
smallest set whose cumulative probability reaches p, then renormalize and sample.
Unlike top-k's fixed count, the kept set grows when the model is uncertain and
shrinks when it is confident.

## How It Works

Given threshold p (commonly 0.9 or 0.95), walk down the sorted probabilities
accumulating mass until the total is at least p; those tokens form the "nucleus".
Everything outside is discarded, the kept probabilities are divided by their sum,
and one token is sampled. When one token already holds more than p of the mass,
the nucleus is that single token and generation is effectively greedy for that
step. When the distribution is flat, dozens or hundreds of tokens may be kept.
This matches the intuition that the number of reasonable continuations varies by
context, and it avoids top-k's twin failure modes of keeping garbage tokens under
confident distributions and cutting good ones under flat distributions.
Temperature is normally applied first.

## Worked Example

Sorted probabilities [0.40, 0.25, 0.15, 0.10, 0.06, 0.04] with p = 0.9:

- Cumulative mass: 0.40, then 0.65, then 0.80, then 0.90 — the fourth token
  reaches the threshold, so the nucleus is the first four.
- Renormalize by their total 0.90: [0.444, 0.278, 0.167, 0.111].
- The last two tokens (10% of the original mass) are excluded.

Contrast a confident step, probabilities [0.92, 0.05, 0.03]: the first token alone
exceeds 0.9, so the nucleus has size 1. Same p, very different set sizes — that
adaptivity is the point.

```csharp
// Smallest top set reaching cumulative probability p, renormalized.
static double[] Nucleus(double[] probabilities, double p)
{
    var kept = new List<double>();
    double cumulative = 0;
    foreach (double prob in probabilities.OrderByDescending(x => x))
    {
        kept.Add(prob);
        cumulative += prob;
        if (cumulative >= p) break;
    }
    return kept.Select(x => x / cumulative).ToArray();
}

// Nucleus([0.40, 0.25, 0.15, 0.10, 0.06, 0.04], 0.9)
//   -> [0.444, 0.278, 0.167, 0.111]
```

## Complexity and Pitfalls

Sorting is O(V log V) per token for vocabulary V, minor beside the forward pass.
Pitfalls: p = 1 disables truncation entirely; p too low (say 0.5) makes output
bland and repetitive; and boundary conventions differ — some implementations keep
the token that crosses p, others drop it — so results vary slightly between
libraries. Combining a high temperature with a high p compounds randomness
quickly.

## Key Takeaways

- Keep the smallest set of top tokens whose cumulative probability reaches p,
  renormalize, and sample.
- Example: [0.40, 0.25, 0.15, 0.10, ...] at p = 0.9 keeps four tokens,
  renormalized to [0.444, 0.278, 0.167, 0.111].
- Set size adapts: one token when confident, many when uncertain.
- Typical p is 0.9-0.95, usually combined with temperature.
