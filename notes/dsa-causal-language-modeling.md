# Causal Language Modeling (CLM)

Causal language modeling is the GPT family's pre-training objective:
predict the next token given only the tokens before it. "Causal"
means the future cannot leak into the past — attention is masked so
position i attends only to positions ≤ i. This single, simple
objective, scaled up, is what produces modern LLMs, because next-token
prediction on enough text forces the model to learn grammar, facts,
and reasoning patterns.

## How It Works

By the chain rule of probability, a sequence's probability factors as
P(x1) · P(x2|x1) · P(x3|x1,x2) · … The model is trained with
cross-entropy at every position to maximize the probability of the
actual next token — unlike MLM's 15%, every position produces loss,
so CLM is sample-efficient. At inference, generation is autoregressive:
sample (or greedily pick) one token, append it, repeat. Decoding
choices — temperature, top-k, top-p — trade coherence against
diversity. Quality is often reported as perplexity: the exponential
of the average per-token loss, interpretable as the effective number
of equally likely choices at each step.

## Worked Example

Suppose the model assigns these probabilities to the true tokens of a
3-token continuation: 0.50, 0.40, 0.25.

- Sequence probability = 0.50 × 0.40 × 0.25 = 0.05.
- Per-token losses: -ln(0.50) ≈ 0.693, -ln(0.40) ≈ 0.916,
  -ln(0.25) ≈ 1.386. Average ≈ (0.693 + 0.916 + 1.386)/3 ≈ 0.998.
- Perplexity = e^0.998 ≈ 2.71 — the model is, on average, as
  uncertain as choosing among about 2.7 equally likely tokens.

A perfect model has perplexity 1; a uniform guess over a 50,000-token
vocabulary has perplexity 50,000. Lower is better, but perplexities
are only comparable with the same tokenizer.

```csharp
// Perplexity from the probabilities of the true tokens.
static double Perplexity(double[] trueTokenProbs)
{
    double avgLoss = trueTokenProbs.Average(p => -Math.Log(p));
    return Math.Exp(avgLoss);
}

// Perplexity(new[] { 0.50, 0.40, 0.25 }) ≈ 2.71
// Sequence probability = 0.50 * 0.40 * 0.25 = 0.05
```

## Complexity and Pitfalls

Training processes all positions in parallel thanks to the causal
mask; generation is inherently sequential, one forward pass per token
(KV caching avoids recomputing the prefix). Pitfalls: exposure bias —
training always sees true prefixes, generation feeds on its own
mistakes, so errors compound; the objective rewards plausible text,
not true text, hence hallucination; left context only means weaker
pure-understanding representations than MLM for some tasks; and
greedy decoding loops, so sampling settings matter.

## Key Takeaways

- CLM = next-token prediction with a causal attention mask; loss at
  every position, unlike MLM's 15%.
- Sequence probability is a product: 0.50 × 0.40 × 0.25 = 0.05.
- Perplexity = e^(average loss); the example gives ≈ 2.71.
- Autoregressive generation is powerful but error-compounding and
  truth-blind by construction.
