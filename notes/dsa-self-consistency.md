# Self-Consistency Decoding: Majority Vote Over Reasoning Paths

Chain-of-thought prompting makes a model reason step by step before answering,
but a single greedy reasoning path can still go wrong early and never recover.
Self-consistency is a simple decoding strategy on top: sample several
independent reasoning paths at nonzero temperature, extract each path's final
answer, and return the answer the majority of paths agree on. Correct
reasoning tends to converge on the same answer; mistakes scatter.

## How It Works

- Sample `n` completions for the same prompt with temperature > 0, so the
  model explores different reasoning routes instead of repeating one greedy
  path.
- Parse the final answer out of each completion (this needs a reliable
  answer format, e.g. "the answer is X", and normalization so "42", "42.0"
  and "$42" count as the same vote).
- Return the **majority answer**. Optionally weight votes by each path's
  average token log-probability, but plain majority vote already captures
  most of the gain.
- The intuition is statistical: if each path is right with probability
  `p > 0.5` and errors are spread across many different wrong answers, the
  correct answer is the single most likely outcome, and majority voting
  amplifies that edge as `n` grows. If `p < 0.5`, voting amplifies the wrong
  answer instead — self-consistency cannot fix a model that is usually wrong.
- Cost scales linearly with `n`: `n` samples means roughly `n` times the
  decode tokens of one greedy answer (batching makes wall-clock cheaper than
  5 separate calls, but the compute is real).

## Worked Example

Model each sampled path as independently correct with probability `p = 0.6`.
The probability that a majority of `n` paths is correct is the binomial tail
sum `P(X > n/2)` for `X ~ Binomial(n, 0.6)`:

```
n = 1:   60.0%   (single sample)
n = 3:   64.8%
n = 5:   68.3%   e.g. P(X≥3) = C(5,3)·0.6³·0.4² + C(5,4)·0.6⁴·0.4 + 0.6⁵
                       = 0.3456 + 0.2592 + 0.0778 = 0.6826
n = 11:  75.3%
n = 21:  82.6%
```

So going from 1 to 5 samples buys about **+8.3 percentage points** of
accuracy in this model, and 21 samples buys +22.6 points — with clearly
diminishing returns per extra sample. The better the base model, the more
voting helps: at `p = 0.7`, just `n = 5` already reaches **83.7%**, and
`n = 11` reaches **92.2%**. (Real paths are not fully independent — they
share the model's biases — so treat these as an upper-bound intuition, not a
guarantee.)

Cost side: if one reasoning path is 300 tokens, `n = 5` generates
5 × 300 = **1,500 tokens** per question versus 300 for greedy decoding.

## Code Sketch

```csharp
// Self-consistency: sample n paths, majority-vote the final answer.
string SelfConsistentAnswer(string prompt, int n, double temperature)
{
    var votes = new Dictionary<string, int>();

    for (int i = 0; i < n; i++)
    {
        string completion = SampleCompletion(prompt, temperature);
        string answer = Normalize(ExtractFinalAnswer(completion));
        votes[answer] = votes.GetValueOrDefault(answer) + 1;
    }

    // Most-voted answer wins; ties broken by first seen.
    return votes.MaxBy(kv => kv.Value).Key;
}

// Binomial check: majority accuracy for p = 0.6, n = 5
// C(5,3)*0.6^3*0.4^2 + C(5,4)*0.6^4*0.4 + 0.6^5 = 0.6826
```

## Key Takeaways

- Self-consistency samples multiple chain-of-thought paths and majority-votes
  the final answer, exploiting that correct reasoning converges while errors
  scatter.
- With per-path accuracy `p = 0.6`, majority-of-5 lifts accuracy to 68.3%
  and majority-of-21 to 82.6% under independence — strong gains, diminishing
  per sample.
- It only helps when the model is right more often than not (`p > 0.5`);
  below that, voting entrenches the wrong answer.
- The price is roughly `n` times the decode compute, so pick `n` by how much
  the accuracy is worth versus latency and cost.
