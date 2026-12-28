# BERT: Bidirectional Encoder Representations

BERT (Devlin et al., 2018) is a Transformer encoder pre-trained with
masked language modeling plus next-sentence prediction, then
fine-tuned per task. Its breakthrough was showing that one
bidirectional pre-trained model, with a small task head added, could
top benchmarks for classification, question answering, and named
entity recognition — the pre-train/fine-tune recipe everything since
has followed.

## How It Works

Input text is WordPiece-tokenized and wrapped as [CLS] sentence A
[SEP] sentence B [SEP]. Each token's embedding is the sum of token,
segment (A or B), and position embeddings. Stacked encoder layers of
multi-head self-attention (no causal mask — every token sees every
other) and feed-forward networks produce contextual vectors. The
final [CLS] vector feeds classification; per-token vectors feed
tagging or span extraction. BERT-base: 12 layers, hidden size 768,
12 attention heads, ~110M parameters. BERT-large: 24 layers, hidden
1024, 16 heads, ~340M parameters.

## Worked Example

Anatomy of BERT-base, by the numbers:

- Head dimension = 768 / 12 heads = 64 per head.
- Feed-forward inner size = 4 × 768 = 3072.
- Token embedding table: vocabulary 30,522 × 768 ≈ 23.4M parameters
  (30,522 × 768 = 23,440,896) — over a fifth of the whole model.
- One encoder layer ≈ attention 4 × 768² plus feed-forward
  2 × 768 × 3072 ≈ 2.36M + 4.72M ≈ 7.08M parameters; 12 layers
  ≈ 84.9M. Adding embeddings lands near the quoted ~110M.

So most parameters live in the layers, but the embedding table is far
from negligible — one reason later models share or shrink it.

```csharp
// Rough BERT-base parameter count (ignoring biases/LayerNorm).
static long BertBaseParams()
{
    long embeddings = 30_522L * 768;              // ≈ 23.4M
    long perLayer = 4L * 768 * 768                // Q,K,V,O projections
                  + 2L * 768 * 3072;              // feed-forward
    return embeddings + 12 * perLayer;            // ≈ 108.4M
}
```

## Complexity and Pitfalls

Self-attention is O(n²) in sequence length, and BERT caps input at
512 tokens — long documents need chunking or newer long-context
encoders. Pitfalls: [MASK] never appears at fine-tune time (the
80/10/10 trick softens this); next-sentence prediction turned out to
help little (RoBERTa dropped it and trained longer); BERT cannot
generate text; and fine-tuning on tiny datasets can be unstable —
lower learning rates and a few epochs work best. DistilBERT keeps
~97% of the quality at 40% fewer parameters.

## Key Takeaways

- Encoder-only, bidirectional, MLM pre-trained; [CLS] for
  classification, token vectors for tagging/QA.
- Base = 12 layers / 768 hidden / 12 heads / ~110M; large = 24 /
  1024 / 16 / ~340M.
- Embeddings alone are 30,522 × 768 ≈ 23.4M parameters; each layer
  ≈ 7.08M.
- 512-token limit and no generation are its structural ceilings.
