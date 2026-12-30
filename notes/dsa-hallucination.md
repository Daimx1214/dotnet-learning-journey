# Hallucination in LLMs

Hallucination is when a language model produces fluent, confident
text that is factually wrong — invented citations, wrong dates,
APIs that do not exist. It is not lying; the model has no belief to
betray. It is generating plausible-sounding text because that is what
it was trained to do, and plausibility and truth are different
objectives.

## How It Works

Two kinds are worth distinguishing:

- **Intrinsic hallucination**: the output contradicts the source it
  was given — summarising a document and changing its numbers, or
  answering against the provided context.
- **Extrinsic hallucination**: the output adds claims that cannot be
  verified from the source — extra "facts" from the model's weights
  that may simply be made up.

Causes: training rewards fluent continuation, not verified truth;
rare or recent facts are weakly represented in training data;
decoding must always produce *some* next token, so the model guesses
rather than staying silent; and long or confusing context makes the
model lose track of what the source actually said.

Mitigations that work in practice:

- **Grounding / RAG**: retrieve relevant documents and instruct the
  model to answer only from them, which turns recall into reading.
- **Citations**: require a citation per claim so errors are visible
  and checkable; uncited claims get flagged or dropped.
- **Abstention**: give the model an explicit "I don't know" option
  and reward using it; a refused answer beats a confident wrong one.
- **Verification passes**: extract claims and check each against
  sources (or a second model) before showing the answer.

## Worked Example

An answer set contains 50 factual claims; checking them against
sources finds 8 unsupported.

```text
hallucination rate = 8 / 50 = 0.16  (16% of claims)
```

After adding retrieval grounding and per-claim citations, the same
50-claim set has 3 unsupported claims: `3 / 50 = 0.06` (6%). The
relative reduction is `(8 − 3) / 8 = 0.625`, a 62.5% drop. Now add
abstention: the system answers only 40 of 50 questions (coverage
`40 / 50 = 0.80`, 80%) and gets 2 of those wrong, an error rate of
`2 / 40 = 0.05` (5%) on answered questions. The trade is explicit:
lower coverage in exchange for higher trust in what is answered.

## Code Sketch

```csharp
// Ground, cite, and abstain: the three mitigations in one flow.
async Task<Answer> AnswerAsync(string question)
{
    var docs = await Retriever.SearchAsync(question, topK: 5);
    if (docs.BestScore < 0.35)
        return Answer.Abstain("No reliable source found.");  // don't guess

    var draft = await Model.CompleteAsync(
        $"Answer ONLY from these sources, cite each claim:\n{docs}\nQ: {question}");

    var claims = ClaimExtractor.Extract(draft);
    var unsupported = claims.Where(c => !docs.Supports(c)).ToList();
    return unsupported.Count == 0
        ? Answer.Ok(draft)
        : Answer.Abstain($"Unverified claims: {unsupported.Count}");
}
```

## Key Takeaways

- Hallucination is fluent invention, split into intrinsic
  (contradicts the source) and extrinsic (unverifiable additions).
- Grounding in retrieved sources and forcing citations cut error
  rates far more than prompt wording alone.
- Abstention trades coverage for trust — usually the right trade.
- Measure claim-level error rate; "sounds right" is not a metric.
