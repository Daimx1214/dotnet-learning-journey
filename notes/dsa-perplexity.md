# Perplexity for Language Models

Perplexity is the standard intrinsic metric for language models: it
measures how surprised the model is by real text, expressed as an
effective branching factor — roughly, how many equally likely choices the
model is hesitating between at each token. Lower is better. A perplexity
of 20 means the model predicts about as well as if it were choosing
uniformly among 20 options at every step.

## How It Works

A language model assigns a probability to each token given the previous
ones. Perplexity is the exponential of the average negative
log-likelihood (cross-entropy loss) per token:
PPL = exp(−(1/N) Σ log p(token_i | context)). With log base 2, it is
2^(average bits per token). Because it is just a transform of the
training loss, perplexity is computed on held-out text to measure
generalization. It connects directly to compression: a model with
perplexity P can encode text at about log₂(P) bits per token. Crucially,
perplexities are only comparable under the same tokenizer and test set —
a model with a larger vocabulary splits text into fewer, harder tokens,
so its per-token perplexity naturally runs higher.

## Worked Example

A model predicts four tokens with probabilities 0.5, 0.25, 0.5, 0.8.

- Negative log-probabilities (nats): −ln 0.5 ≈ 0.6931, −ln 0.25 ≈
  1.3863, −ln 0.5 ≈ 0.6931, −ln 0.8 ≈ 0.2231.
- Average: (0.6931 + 1.3863 + 0.6931 + 0.2231) / 4 = 2.9957 / 4 ≈
  0.7489 nats per token.
- Perplexity = e^0.7489 ≈ 2.11. In bits, that is 0.7489 / ln 2 ≈ 1.080
  bits per token, and 2^1.080 ≈ 2.11, the same number.

Sanity anchors: a model guessing uniformly over a 1,000-word vocabulary
has perplexity exactly 1,000. A model that is 90% sure of every token
(p = 0.9 each) has perplexity 1/0.9 ≈ 1.11. Real large language models
reach single-digit perplexity on typical English text with their own
tokenizers.

```csharp
// Perplexity from the probabilities a model assigned to the true tokens.
static double Perplexity(double[] tokenProbs)
{
    double avgNll = tokenProbs.Average(p => -Math.Log(p)); // nats/token
    return Math.Exp(avgNll);
}

// Perplexity(new[] { 0.5, 0.25, 0.5, 0.8 }) ≈ 2.11
// Uniform guessing over 1000 words -> 1000; p = 0.9 always -> ≈ 1.11
```

## Complexity and Pitfalls

Computing perplexity is one forward pass over the test text, O(N) in
tokens. Pitfalls: comparing perplexities across different tokenizers or
test sets, which is meaningless; including the prompt or padding tokens
in the average, which dilutes the score; and treating lower perplexity
as proof of better downstream quality — it correlates, but a model can
have great perplexity and still reason poorly or generate dull text.
Report the tokenizer, dataset, and context length alongside any number.

## Key Takeaways

- Perplexity = exp(average negative log-likelihood per token); lower is
  better, interpretable as an effective branching factor.
- Example: probabilities 0.5/0.25/0.5/0.8 give ≈ 0.7489 nats/token and
  perplexity ≈ 2.11 (≈ 1.080 bits/token).
- Uniform guessing over 1,000 words gives perplexity 1,000; p = 0.9
  always gives ≈ 1.11.
- Only comparable with the same tokenizer and test set.
