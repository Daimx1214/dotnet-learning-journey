# Speculative Decoding

Autoregressive generation is slow because the big target model must run once
per token, and each run is bottlenecked by reading all its weights from memory.
Speculative decoding speeds this up with a small, fast draft model: the draft
proposes several tokens cheaply, then the target model verifies all of them in
a single parallel forward pass — the same cost as generating one token. Tokens
the target agrees with are kept; the first disagreement is corrected by the
target. Done with the right acceptance rule, the output distribution is exactly
the target model's, so quality is unchanged — only latency improves.

## How It Works

The draft model autoregressively generates gamma candidate tokens (say 5). The
target model then scores the sequence in one pass, giving its probability for
each drafted token. A drafted token x is accepted with probability
min(1, p_target(x) / p_draft(x)); on the first rejection, a replacement token is
sampled from the adjusted residual distribution and the rest of the draft is
discarded. If every drafted token is accepted, the target's extra prediction
yields one bonus token for free. Because verification is parallel, one target
pass can commit several tokens at once, and the better the draft model matches
the target, the more tokens survive each round.

## Worked Example

Suppose each drafted token is accepted independently with probability
alpha = 0.8 and the draft length is gamma = 5. The expected number of tokens
committed per target pass is (1 - alpha^(gamma+1)) / (1 - alpha):

- alpha = 0.8, gamma = 5: (1 - 0.8^6) / 0.2 = 3.69 tokens per target pass,
  versus 1 token per pass without speculation — up to ~3.7x fewer expensive
  passes, minus the cheap draft cost.
- The chance all 5 drafts are accepted is 0.8^5 = 0.328, about one round in
  three, which also earns the bonus token.
- A weaker draft with alpha = 0.5 yields only (1 - 0.5^6) / 0.5 = 1.97 tokens
  per pass, while a strong draft at alpha = 0.9 yields 4.69 — acceptance rate,
  not draft length, is what matters most.

```csharp
// Expected tokens committed per target-model pass.
static double ExpectedTokens(double alpha, int gamma)
    => (1 - Math.Pow(alpha, gamma + 1)) / (1 - alpha);

// ExpectedTokens(0.8, 5) -> 3.689
// ExpectedTokens(0.5, 5) -> 1.969
// ExpectedTokens(0.9, 5) -> 4.686
```

## Complexity and Pitfalls

The target model still runs O(1) passes per round, but each round commits
several tokens, so effective latency drops roughly by the acceptance-driven
factor above. Pitfalls: a draft model that is too slow or poorly matched eats
the gains; drafting too many tokens wastes work when early rejection is likely;
and greedy "accept if argmax matches" shortcuts change the output distribution —
the probabilistic acceptance rule is what guarantees exactness. Variants like
Medusa and EAGLE replace the separate draft model with extra prediction heads
on the target itself.

## Key Takeaways

- A cheap draft model proposes gamma tokens; the target verifies them all in
  one parallel pass.
- The acceptance rule min(1, p_target / p_draft) keeps the output distribution
  identical to the target model's.
- Expected tokens per pass = (1 - alpha^(gamma+1)) / (1 - alpha); at
  alpha = 0.8, gamma = 5 that is 3.69.
- Speedup lives and dies by the draft's acceptance rate.
