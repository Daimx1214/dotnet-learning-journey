# Top-K Sampling

Sampling from the full vocabulary lets a language model occasionally draw a wildly
unlikely token, and one bad token can derail everything after it. Top-k sampling
truncates the distribution first: keep only the k most probable tokens,
renormalize their probabilities to sum to 1, and sample from those. It is usually
combined with temperature.

## How It Works

Sort the next-token probabilities descending, keep the first k, zero out the rest,
and divide each kept probability by their total so the truncated distribution sums
to 1. With k = 1 this is exactly greedy decoding; as k grows toward the vocabulary
size it approaches plain sampling. Common values are k = 40 or 50. The appeal is a
hard safety bound: no token outside the top k can ever appear, however the random
draw falls. The weakness is that k is fixed while distributions vary — when the
model is confident, the 40th token may be garbage that should never be sampled;
when it is genuinely uncertain among hundreds of options, k = 40 may cut off good
continuations. Nucleus sampling adapts the cutoff to the distribution's shape
instead.

## Worked Example

Next-token probabilities, already sorted: [0.40, 0.25, 0.15, 0.10, 0.06, 0.04],
with k = 3.

- Keep [0.40, 0.25, 0.15]; their total is 0.80.
- Renormalize: 0.40/0.80 = 0.500, 0.25/0.80 = 0.3125, 0.15/0.80 = 0.1875.
- Sample from [0.500, 0.3125, 0.1875]; the remaining three tokens, which held 20%
  of the original mass, now have probability 0.

Note the top token's chance rose from 40% to 50% — truncation redistributes the
removed mass proportionally.

```csharp
// Keep the k largest probabilities and renormalize them.
static double[] TopK(double[] probabilities, int k)
{
    double[] top = probabilities
        .OrderByDescending(p => p)
        .Take(k)
        .ToArray();
    double sum = top.Sum();
    return top.Select(p => p / sum).ToArray();
}

// TopK([0.40, 0.25, 0.15, 0.10, 0.06, 0.04], 3)
//   -> [0.500, 0.3125, 0.1875]
```

## Complexity and Pitfalls

A full sort is O(V log V) per token for vocabulary V; a partial selection is O(V),
and either is minor next to the model forward pass. Pitfalls: forgetting to
renormalize after truncation, which biases any sampler that assumes probabilities
sum to 1; choosing k so small that output turns repetitive; and applying top-k
before temperature, which changes which tokens survive compared with the usual
temperature-first order — be consistent with the framework you use.

## Key Takeaways

- Keep the k best tokens, renormalize, then sample; k = 1 is greedy.
- Example: [0.40, 0.25, 0.15, ...] with k = 3 becomes [0.500, 0.3125, 0.1875].
- Gives a hard bound against unlikely tokens derailing generation.
- Fixed k ignores distribution shape; nucleus sampling adapts instead.
