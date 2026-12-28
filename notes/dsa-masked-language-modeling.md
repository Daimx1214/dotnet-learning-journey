# Masked Language Modeling (MLM)

Masked language modeling is BERT's pre-training objective: hide some
tokens in a sentence and train the model to reconstruct them from
both left and right context. Unlike left-to-right language modeling,
the model sees the whole sentence around each gap, which is why MLM
produces strong bidirectional representations for understanding tasks
like classification, search, and question answering.

## How It Works

For each training sequence, select 15% of tokens at random. Of those
selected tokens: 80% are replaced with a special [MASK] token, 10%
with a random token, and 10% are left unchanged. The model predicts
the original token at each selected position, and loss (cross-entropy)
is computed only on those positions. The 80/10/10 split exists
because [MASK] never appears in real downstream text — the random and
unchanged cases force the model to build good representations for
every token, not just masked ones, and to not blindly trust the input.

## Worked Example

A 200-token training sequence:

- Selected for prediction: 15% × 200 = 30 tokens.
- Replaced by [MASK]: 80% × 30 = 24 tokens.
- Replaced by a random token: 10% × 30 = 3 tokens.
- Left unchanged: 10% × 30 = 3 tokens.
- The other 170 tokens contribute no loss directly, only context.

If at one selected position the model assigns probability 0.70 to the
correct original token, that position's loss is -ln(0.70) ≈ 0.357.
Assigning only 0.10 would cost -ln(0.10) ≈ 2.303 — cross-entropy
punishes confident wrongness hard, which is the point.

```csharp
// Cross-entropy loss for one masked position.
static double MaskedLoss(double probOfTrueToken)
    => -Math.Log(probOfTrueToken);

// MaskedLoss(0.70) ≈ 0.357; MaskedLoss(0.10) ≈ 2.303
// Selection for 200 tokens: 30 chosen = 24 [MASK] + 3 random + 3 kept
```

## Complexity and Pitfalls

Only 15% of positions produce loss per sequence, so MLM needs more
training steps than causal LM to see the same number of predictions —
one reason BERT training was famously compute-heavy. Pitfalls:
[MASK] mismatch between pre-training and fine-tuning; the model
assumes masked tokens are independent given context, so it cannot
generate coherent text token-by-token (that is the decoder's job);
masking whole words/spans (SpanBERT, whole-word masking) works better
than masking subword pieces. ELECTRA's replaced-token detection is a
more sample-efficient cousin.

## Key Takeaways

- MLM: predict 15% of tokens from full bidirectional context.
- The 80/10/10 rule: of 30 selected tokens in 200, 24 become [MASK],
  3 random, 3 unchanged.
- Loss is cross-entropy on selected positions only; p = 0.70 costs
  ≈ 0.357, p = 0.10 costs ≈ 2.303.
- Superb for understanding, unusable for left-to-right generation.
