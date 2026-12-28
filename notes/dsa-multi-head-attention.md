# Multi-Head Attention

A single attention head (see the attention mechanism note) produces one weighted
average of value vectors, so it can only express one kind of relationship at a
time. Multi-head attention runs several heads in parallel, each with its own
learned query, key, and value projections, letting different heads track different
patterns — one might follow syntax, another coreference, another nearby words.

## How It Works

The model width d is split across h heads, so each head works in dimension d_k = d
/ h. Each head computes scaled dot-product attention independently: softmax(QK^T /
sqrt(d_k)) V. The head outputs are concatenated back to width d and mixed by a
learned output matrix W_O. Splitting rather than duplicating keeps the total cost
the same as one full-width head: with d = 512 and h = 8, each head has d_k = 64,
its query matrix is 512 x 64 = 32,768 parameters, and all 8 heads together hold
262,144 — exactly one 512 x 512 matrix. The scaling factor sqrt(d_k) = 8 keeps dot
products from growing so large that softmax saturates and gradients vanish.

## Worked Example

Two toy heads, each outputting 2 numbers, over two tokens:

- Head 1: weights [0.7, 0.3], values [1, 0] and [0, 2], so its output is [0.7 x 1
  + 0.3 x 0, 0.7 x 0 + 0.3 x 2] = [0.7, 0.6].
- Head 2: weights [0.2, 0.8], values [2, 1] and [0, 1], so its output is [0.2 x 2
  + 0.8 x 0, 0.2 x 1 + 0.8 x 1] = [0.4, 1.0].
- Concatenated: [0.7, 0.6, 0.4, 1.0]. If W_O simply adds the two heads pairwise,
  the result is [0.7 + 0.4, 0.6 + 1.0] = [1.1, 1.6].

In a real model W_O is learned, so it decides how much each head's findings
contribute to each output dimension.

```csharp
// Concatenate head outputs, then mix with a simple W_O that
// adds the two heads pairwise (real W_O is learned).
static double[] CombineHeads(double[] head1, double[] head2)
{
    var concat = head1.Concat(head2).ToArray(); // [0.7, 0.6, 0.4, 1.0]
    return new[]
    {
        concat[0] + concat[2], // 1.1
        concat[1] + concat[3], // 1.6
    };
}
```

## Complexity and Pitfalls

Total work stays O(n^2 x d) for sequence length n; heads parallelize well on GPUs.
Pitfalls: too many heads makes d_k tiny and each head too weak to express much;
forgetting the 1/sqrt(d_k) scale (using sqrt(d) instead) mis-scales every head;
and inspecting one head's attention map and over-interpreting it — heads are not
guaranteed to be human-readable or individually necessary, and some can be pruned
with little loss.

## Key Takeaways

- h heads each attend in d/h dimensions with separate projections; outputs are
  concatenated and mixed by W_O.
- Splitting keeps cost equal to one full-width head: 8 heads of 512 x 64 equal one
  512 x 512 matrix (262,144 parameters).
- Scale by sqrt(d_k) — 8 when d_k = 64 — to keep softmax trainable.
- Different heads can specialize, but do not over-read single heads.
