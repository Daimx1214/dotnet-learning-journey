# GPT: The Decoder-Only Transformer

GPT (Generative Pre-trained Transformer) stacks only the Transformer's
decoder blocks — with the cross-attention removed — and trains them
with causal language modeling. Where BERT reads bidirectionally to
understand, GPT reads left-to-right to generate. Scaling this recipe
is the direct line from GPT-1 (117M parameters, 2018) through GPT-2
(1.5B) and GPT-3 (175B, 2020) to today's LLMs.

## How It Works

Each block is masked multi-head self-attention (position i sees only
positions ≤ i) plus a feed-forward network, with residual connections
and layer normalization. Training predicts every next token in
parallel under the mask. Generation is autoregressive: run the model,
pick a token from the output distribution, append it, repeat. To
avoid recomputing attention over the whole prefix each step, the keys
and values of past tokens are stored in a KV cache — trading memory
for speed. Prompting works because the model completes patterns: a
few examples in the prompt (few-shot) steer behaviour with no weight
updates at all.

## Worked Example

KV-cache size for a GPT-2-small-shaped model (12 layers, hidden 768)
at sequence length 1024, storing K and V in fp16 (2 bytes):

- Per layer per token: K 768 values + V 768 values = 1536 values.
- Total values = 12 layers × 1024 tokens × 1536 = 18,874,368.
- Bytes = 18,874,368 × 2 = 37,748,736 bytes = exactly 36 MiB.

That is for one sequence of a small model. Scale to 96 layers, hidden
12,288 (GPT-3's shape) and the cache per token grows by a factor of
(96 × 12,288)/(12 × 768) = 128 — which is why long-context inference
is memory-bound and techniques like grouped-query attention exist.

```csharp
// KV-cache size in MiB for one sequence (fp16 = 2 bytes/value).
static double KvCacheMiB(int layers, int hidden, int seqLen)
{
    long values = (long)layers * seqLen * 2 * hidden; // K and V
    return values * 2.0 / (1024 * 1024);
}

// KvCacheMiB(layers: 12, hidden: 768, seqLen: 1024) == 36.0 MiB
```

## Complexity and Pitfalls

Training attention is O(n²) in context length; generation costs one
forward pass per token, dominated by reading all weights from memory
each step — hence batching and quantization matter so much. Pitfalls:
hallucination (plausible ≠ true), error compounding over long
generations, quadratic cost growth with context, and sensitivity to
prompt wording. The model has no memory beyond its context window
unless you add retrieval or tools around it.

## Key Takeaways

- Decoder-only + causal mask + next-token loss = the GPT recipe.
- Generation is autoregressive; the KV cache makes it practical.
- 12 layers / 768 hidden / 1024 tokens in fp16 = exactly 36 MiB of
  KV cache per sequence.
- Scale brought few-shot prompting; hallucination came with it.
