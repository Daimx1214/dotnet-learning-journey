# LLM-as-a-Judge Evaluation

LLM-as-a-judge means using a capable language model to grade the
outputs of another system — for example scoring chatbot answers for
helpfulness or correctness. It is far cheaper and faster than human
grading, so it can run on thousands of examples, but the judge is
itself a model with biases, so its scores must be validated against
human judgement before you trust them.

## How It Works

- **Pointwise scoring**: the judge sees one answer and a rubric
  ("score 1–5 for correctness, 1–5 for clarity") and returns scores,
  ideally with a short justification before the score.
- **Pairwise comparison**: the judge sees two answers (A and B) and
  picks the better one. Pairwise is usually more reliable than
  absolute scores because comparing is easier than calibrating a
  scale, and it directly answers "is the new version better?".
- **Known biases**: position bias (favouring whichever answer comes
  first), verbosity bias (favouring longer answers), and
  self-preference (favouring outputs from its own model family).
- **Mitigations**: run each pair in both orders and only count
  consistent wins, keep the rubric explicit, hide which system
  produced which answer, and use a judge from a different family
  than the system under test when possible.
- **Validation**: grade a sample with humans too and measure
  agreement. If the judge does not track humans on the sample, its
  scores on the full set mean little.

## Worked Example

A judge and a human both label 100 answers as pass/fail and agree on
84 of them. Raw agreement is `84 / 100 = 0.84`. But some agreement
happens by chance: suppose chance agreement given the label rates is
0.52. Cohen's kappa corrects for that:

```text
kappa = (observed − chance) / (1 − chance)
      = (0.84 − 0.52) / (1 − 0.52)
      = 0.32 / 0.48
      ≈ 0.67
```

A kappa around 0.67 is usually read as substantial agreement — good
enough for tracking regressions, not a replacement for humans on
high-stakes calls. Position bias check: if the judge picks the
first-presented answer in 58 of 100 pairs where humans see a tie,
that is a `58 / 100 = 58%` first-position win rate instead of the
expected 50%, a measurable bias to correct by swapping orders.

## Code Sketch

```csharp
// Pairwise judging with order swapping to cancel position bias.
async Task<Verdict> CompareAsync(string prompt, string a, string b)
{
    var first  = await Judge.PickAsync(prompt, a, b);  // A shown first
    var second = await Judge.PickAsync(prompt, b, a);  // B shown first

    if (first.Winner == "A" && second.Winner == "B") return Verdict.AWins;
    if (first.Winner == "B" && second.Winner == "A") return Verdict.BWins;
    return Verdict.Tie;  // judge flipped with order: position bias, no signal
}
```

## Key Takeaways

- LLM judges scale evaluation cheaply, but they are biased graders,
  not ground truth.
- Pairwise comparison with swapped order is more trustworthy than
  raw pointwise scores.
- Always validate against a human-labelled sample and report
  agreement (e.g. Cohen's kappa), not just judge scores.
- An explicit rubric and hidden system identity reduce bias.
