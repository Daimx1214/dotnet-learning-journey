# Chain-of-Thought Prompting

Chain-of-thought (CoT) prompting asks a language model to write out intermediate
reasoning steps before giving a final answer, instead of answering in one jump.
For multi-step problems — arithmetic, logic, planning — generating the steps
first measurably improves accuracy, because each step only has to be locally
correct and the model can condition on its own earlier work.

## How It Works

A direct answer forces the model to do all computation inside one forward pass
per token. Writing steps turns the problem into a sequence of easier sub-
problems: the partial results sit in the context, where later tokens can read
them. CoT can be elicited with few-shot examples that show reasoning, or simply
by instructing the model to think step by step. A stronger variant,
self-consistency, samples several independent reasoning chains at a nonzero
temperature and takes a majority vote over the final answers, trading compute
for reliability.

## Worked Example

Model a 5-step problem where each step is independently correct with
probability 0.90. The whole chain succeeds with probability 0.90^5 = 0.59049,
about 59%. Raising per-step accuracy to 0.95 lifts the chain to 0.95^5 =
0.77378, about 77% — small per-step gains compound. Conversely, a 10-step chain
at 0.90 per step succeeds only 0.90^10 = 0.34868 of the time, which is why long
chains drift.

Now add self-consistency: sample 5 chains, each landing on the correct answer
with probability 0.60, and take the majority. The probability that at least 3
of 5 are correct is the binomial tail, about 0.6826 — better than a single
chain's 0.60. If each chain is right with probability 0.70, majority-of-5
reaches about 0.8369. Voting helps most when individual chains are decent but
not certain.

```csharp
// Probability a chain of independent steps all succeed,
// and majority-vote success for self-consistency.
static double ChainSuccess(double perStep, int steps)
    => Math.Pow(perStep, steps);

// ChainSuccess(0.90, 5)  -> 0.59049
// ChainSuccess(0.95, 5)  -> 0.77378
// ChainSuccess(0.90, 10) -> 0.34868
// Majority of 5 chains at p = 0.60 -> about 0.6826
// Majority of 5 chains at p = 0.70 -> about 0.8369
```

## Complexity and Pitfalls

CoT costs extra output tokens and latency on every call, and self-consistency
multiplies that by the number of samples. Pitfalls: a fluent chain can still
contain a wrong step, and later steps build on it confidently; the written
reasoning is not guaranteed to reflect the model's real computation, so it is
weak evidence in audits; and for simple lookup questions, forced reasoning adds
cost and sometimes talks the model out of a correct instant answer. The
independence assumption above is also optimistic — errors across steps and
samples are correlated in practice.

## Key Takeaways

- Writing intermediate steps turns one hard jump into several easier ones.
- Chain success compounds multiplicatively: 0.90^5 = 0.59049, but 0.95^5 =
  0.77378.
- Self-consistency majority voting lifts 0.60 single-chain accuracy to about
  0.6826 with 5 samples.
- Pay for reasoning only where the problem is genuinely multi-step.
