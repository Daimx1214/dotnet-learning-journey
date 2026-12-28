# Greedy Decoding

A language model outputs a probability distribution over the next token (see the
softmax note); decoding is the strategy for turning those distributions into
actual text. Greedy decoding is the simplest choice: at every step, pick the
single most probable token, append it, and repeat until an end token or a length
limit. It is deterministic — the same prompt always gives the same output.

## How It Works

Each step runs the model on the prompt plus everything generated so far, takes the
argmax of the next-token distribution, and feeds that token back in. No
randomness, no lookahead, no bookkeeping beyond the current sequence. This makes
greedy decoding fast and reproducible, which suits tasks with one right answer,
like translation, code completion, or classification-style generation. Its
weakness is myopia: a locally best token can lead into a dead end, and because the
choice is never revisited, small early mistakes compound. In open-ended text it
also tends to fall into repetitive loops, since the most probable continuation of
a repeated phrase is often to repeat it again.

## Worked Example

Suppose the first-token distribution favours A over B, but B leads to a far more
confident continuation:

- Step 1: P(A) = 0.51, P(B) = 0.49. Greedy picks A.
- After A, the best next token has probability 0.51, so the two-token sequence
  A-then-best has joint probability 0.51 x 0.51 = 0.2601.
- After B, the best next token has probability 0.99, giving 0.49 x 0.99 = 0.4851 —
  nearly twice as probable overall.

Greedy never sees this because it commits to A before knowing what follows. Beam
search fixes exactly this by keeping several candidate sequences alive and
comparing their total probabilities.

```csharp
// Greedy choice: index of the most probable token.
static int GreedyPick(double[] probabilities)
{
    int best = 0;
    for (int i = 1; i < probabilities.Length; i++)
        if (probabilities[i] > probabilities[best])
            best = i;
    return best;
}

// GreedyPick([0.51, 0.49]) -> 0, even though token 1
// leads to the more probable full sequence (0.4851 vs 0.2601).
```

## Complexity and Pitfalls

Decoding costs one model forward pass per generated token (with a KV cache, each
pass only processes the new token); the argmax itself is O(vocabulary). Pitfalls:
repetition loops in long generations; ties broken arbitrarily by argmax order; and
assuming greedy output is the most probable sequence — as the example shows, it
often is not. For creative text, sampling methods usually read better.

## Key Takeaways

- Greedy decoding always takes the argmax token: fast, deterministic,
  reproducible.
- It is myopic: 0.51 then 0.51 (joint 0.2601) beats 0.49 then 0.99 (joint 0.4851)
  under greedy, despite being less probable overall.
- Good for translation and other single-answer tasks; prone to loops in open-ended
  generation.
- Beam search and sampling are the usual alternatives.
