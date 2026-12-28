# Positional Encoding

Self-attention is permutation-invariant: shuffle the input tokens and the outputs
shuffle the same way, so the model cannot tell "dog bites man" from "man bites
dog". Positional encoding fixes this by adding a position-dependent vector to each
token embedding (see the word embeddings note) before the first block. The
original Transformer uses fixed sine and cosine waves of different frequencies.

## How It Works

For position pos and dimension pair i in a model of width d:

- PE(pos, 2i) = sin(pos / 10000^(2i/d))
- PE(pos, 2i+1) = cos(pos / 10000^(2i/d))

Early dimensions oscillate fast (changing every position), later ones very slowly,
so each position gets a unique fingerprint across scales — like binary counting
with smooth waves. A handy property: PE(pos + k) is a linear function of PE(pos)
for fixed offset k, so attention can learn relative-position patterns.
Alternatives include learned positional embeddings (GPT, BERT; capped at a maximum
length) and rotary embeddings (RoPE, used by LLaMA), which rotate query/key
vectors by an angle proportional to position.

## Worked Example

Take d = 4, so i = 0 uses denominator 10000^0 = 1 and i = 1 uses 10000^(2/4) =
100.

- pos 0: [sin 0, cos 0, sin 0, cos 0] = [0, 1, 0, 1].
- pos 1: [sin 1, cos 1, sin 0.01, cos 0.01] ≈ [0.8415, 0.5403, 0.0100, 1.0000].
- pos 2: [sin 2, cos 2, sin 0.02, cos 0.02] ≈ [0.9093, -0.4161, 0.0200, 0.9998].

The first pair swings wildly between neighbouring positions while the second pair
barely moves — together they pinpoint the position.

```csharp
// Sinusoidal positional encoding for one position.
static double[] PositionalEncoding(int pos, int dModel)
{
    var pe = new double[dModel];
    for (int i = 0; i < dModel / 2; i++)
    {
        double angle = pos / Math.Pow(10000, 2.0 * i / dModel);
        pe[2 * i] = Math.Sin(angle);
        pe[2 * i + 1] = Math.Cos(angle);
    }
    return pe;
}

// PositionalEncoding(1, 4) -> [0.8415, 0.5403, 0.0100, 1.0000]
```

## Complexity and Pitfalls

Computing encodings is O(n x d), negligible next to attention, and they can be
precomputed once. Pitfalls: learned embeddings cannot extrapolate beyond their
trained maximum length, which is one reason RoPE and sinusoidal schemes remain
popular; adding encodings only at the input means deeper layers must carry
position information forward themselves; and scaling embeddings by sqrt(d) before
adding (as the original paper does) matters, or the positional signal can swamp
token meaning.

## Key Takeaways

- Attention alone is order-blind; positional encoding injects order.
- Sine/cosine pairs at geometrically spaced frequencies give every position a
  unique, multi-scale fingerprint.
- Example at d = 4: pos 1 ≈ [0.8415, 0.5403, 0.0100, 1.0000].
- Learned embeddings cap sequence length; sinusoidal and RoPE extrapolate better.
