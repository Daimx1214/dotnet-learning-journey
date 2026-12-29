# Mixture of Experts (MoE)

A Mixture of Experts layer replaces the single feed-forward network in a
Transformer block with many parallel feed-forward networks, called experts, plus
a small router that sends each token to only a few of them. The model can hold
far more total parameters than a dense model while doing roughly the same amount
of arithmetic per token, because most experts sit idle for any given token.
Models such as Mixtral and Switch Transformer use this trick to scale capacity
without scaling compute at the same rate.

## How It Works

The router is a single linear layer that scores every expert for the incoming
token. In top-k routing, the k highest-scoring experts are selected, their
outputs are weighted by the (renormalized) router probabilities, and summed.
Top-1 routing (Switch Transformer) is cheapest; top-2 (Mixtral) lets tokens
combine two specializations. Because the router could collapse onto a few
popular experts and starve the rest, training adds a load-balancing auxiliary
loss that rewards spreading tokens evenly, and each expert has a capacity limit
on how many tokens it accepts per batch — overflow tokens skip the expert layer
through the residual connection. Attention layers stay dense and shared; only
the feed-forward sub-layer is sparsified.

## Worked Example

Take a block with model width d = 512, feed-forward width 2048, E = 8 experts,
and top-2 routing, ignoring biases:

- One expert is a normal feed-forward network: 2 x 512 x 2048 = 2,097,152
  parameters.
- All 8 experts together hold 16,777,216 parameters, and the router adds just
  512 x 8 = 4,096 — so the layer stores about 8x the parameters of a dense
  feed-forward layer.
- But each token only runs through 2 experts: 2 x 2,097,152 = 4,194,304 active
  parameters, i.e. 2x the dense compute, not 8x.

That gap between stored parameters (8x) and active parameters (2x) is the whole
point: memory grows, per-token FLOPs grow much more slowly.

```csharp
// Stored vs active parameters in a top-k MoE feed-forward layer.
static (long Stored, long Active) MoeParameters(
    int dModel, int dFeedForward, int experts, int topK)
{
    long oneExpert = 2L * dModel * dFeedForward;
    long router = (long)dModel * experts;
    return (oneExpert * experts + router, oneExpert * topK);
}

// MoeParameters(512, 2048, 8, 2) -> Stored 16,781,312, Active 4,194,304
```

## Complexity and Pitfalls

Compute per token is O(k) experts instead of O(E), but memory is O(E): every
expert's weights must live somewhere, usually spread across GPUs with all-to-all
communication to route tokens, which becomes the bottleneck. Pitfalls: router
collapse without a balancing loss; token dropping when an expert exceeds its
capacity; and quoting "total parameters" as if they were all active — a
47B-parameter MoE may only activate ~13B per token, which is the number that
drives latency.

## Key Takeaways

- MoE swaps one feed-forward network for E experts plus a router; each token
  uses only the top-k.
- Stored parameters scale with E, active compute scales with k — capacity and
  FLOPs are decoupled.
- Load-balancing losses and expert capacity limits keep routing from collapsing
  or overflowing.
- Always ask for active parameters, not just total, when judging speed.
