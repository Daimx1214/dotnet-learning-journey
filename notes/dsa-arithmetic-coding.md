# Arithmetic Coding: A Message as a Fraction

Arithmetic coding is a lossless compression method that encodes an entire message as a single
number in the interval [0, 1). Where Huffman coding assigns each symbol a whole number of bits —
never less than one bit per symbol — arithmetic coding effectively assigns fractional bits, so a
symbol that occurs 90% of the time can cost far less than one bit on average. It is the entropy
coder inside JPEG (in its original spec), H.264/H.265 (as CABAC), bzip2's successors, and many
modern codecs.

## How the interval narrows

Each symbol owns a sub-interval of [0, 1) proportional to its probability. Encoding starts with
the full interval and, for each symbol in the message, zooms into that symbol's slice of the
*current* interval:

```text
width = high - low
high  = low + width * symbolHigh
low   = low + width * symbolLow
```

After processing every symbol, any number inside the final interval identifies the message
uniquely. The encoder outputs enough binary digits to pin down such a number. The final interval's
width equals the product of the symbol probabilities, so the number of bits needed is about
`-log2(probability of the message)` — exactly the information-theoretic cost. Decoding reverses
the process: given the number, find which symbol's slice it falls in, rescale, and repeat.

## Worked example: encoding BAC

Suppose the alphabet is A, B, C with probabilities P(A) = 0.6, P(B) = 0.2, P(C) = 0.2. The symbol
intervals are A = [0, 0.6), B = [0.6, 0.8), C = [0.8, 1). Encode the message `BAC`:

- Start: [0, 1). Symbol **B** takes its slice: [0.6, 0.8). Width 0.2.
- Symbol **A** takes the first 60% of [0.6, 0.8): low stays 0.6,
  high = 0.6 + 0.2 x 0.6 = 0.72. Interval [0.6, 0.72). Width 0.12.
- Symbol **C** takes the last 20% of [0.6, 0.72):
  low = 0.6 + 0.12 x 0.8 = 0.696, high = 0.72. Interval [0.696, 0.72).

The final width is 0.024 = 0.2 x 0.6 x 0.2, the product of the probabilities, so the message
carries -log2(0.024) ≈ 5.38 bits of information. A 6-bit fraction inside the interval is 0.703125
= binary `0.101101`, so the encoder can output the bits `101101` (plus a way for the decoder to
know the message length).

Decoding 0.703125: it lies in B's slice [0.6, 0.8), so the first symbol is B. Rescale: (0.703125 -
0.6) / 0.2 = 0.515625, which lies in A's slice [0, 0.6), so the second symbol is A. Rescale again:
0.515625 / 0.6 = 0.859375, which lies in C's slice [0.8, 1) — the message is `BAC`, recovered
exactly.

For comparison, Huffman coding here gives A one bit and B/C two bits, an average of 0.6 x 1 + 0.2
x 2 + 0.2 x 2 = 1.4 bits per symbol. The entropy of the source is about 1.371 bits per symbol, and
arithmetic coding approaches that limit over long messages, while Huffman is stuck at 1.4 because
it cannot spend fractional bits. The gap is dramatic for skewed sources: ten A's in a row cost 10
Huffman bits but only -log2(0.6^10) ≈ 7.37 bits arithmetically.

## A minimal C# sketch

Real implementations use integer arithmetic with renormalisation (shifting bits out as the
interval shrinks) to avoid floating-point underflow. The shape, though, is the loop below:

```csharp
public static (double Low, double High) Encode(
    string message,
    IReadOnlyDictionary<char, (double Lo, double Hi)> intervals) {
    double low = 0.0, high = 1.0;
    foreach (char symbol in message) {
        (double symbolLo, double symbolHi) = intervals[symbol];
        double width = high - low;
        high = low + width * symbolHi; low = low + width * symbolLo;
    }
    return (low, high); // output any binary fraction inside [low, high)
}
public static string Decode(
    double code, int length,
    IReadOnlyDictionary<char, (double Lo, double Hi)> intervals) {
    var result = new StringBuilder();
    for (int i = 0; i < length; i++) {
        foreach ((char symbol, (double lo, double hi)) in intervals)
            if (code >= lo && code < hi) {
                result.Append(symbol);
                code = (code - lo) / (hi - lo); // rescale into [0, 1)
                break;
            }
    }
    return result.ToString();
}
```

## Complexity, use cases, and pitfalls

Encoding and decoding are O(n) in the message length, with a small constant, but the coder is only
as good as its probability model. Arithmetic coding itself does no modelling — it just converts
probabilities to bits efficiently. Pair it with an adaptive model (update symbol frequencies as
you go, or condition on context, as CABAC does) and it compresses far better than any fixed code.

Pitfalls that bite in practice:

- Floating point runs out of precision after a few dozen symbols. Production
  coders keep `low`/`high` as fixed-point integers and emit bits as soon as the
  top bits of the interval agree (renormalisation), handling the tricky
  "underflow" case where the interval straddles 0.5.
- The decoder must know when to stop: encode the message length first, or add an
  end-of-stream symbol with its own probability slice.
- A single bit error corrupts everything after it, because the whole message is
  one number. Formats that need error resilience restart the coder periodically.

## Key Takeaways

- Arithmetic coding represents the whole message as a number in [0, 1), narrowing
  an interval by each symbol's probability slice.
- Final interval width = product of symbol probabilities, so the cost is about
  -log2 of that product — fractional bits per symbol, beating Huffman's 1-bit floor.
- Decoding repeatedly finds which symbol slice contains the number and rescales.
- Real coders use integer renormalisation, need a length or end symbol, and live
  or die by the quality of their probability model.
