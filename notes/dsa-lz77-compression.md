# LZ77: Compression by Pointing Backwards

LZ77, published by Abraham Lempel and Jacob Ziv in 1977, is the foundation of most modern
compression: DEFLATE (zip, gzip, PNG), LZ4, Snappy, Zstandard and Brotli all descend from it. The
idea is disarmingly simple — when a sequence of bytes has appeared before, do not store it again;
store a reference back to its earlier occurrence instead.

## How it works

The encoder slides a window over the input. The window has two parts:

- The **search buffer**: the last `W` bytes already encoded (for example
  32 KB in DEFLATE).
- The **lookahead buffer**: the next bytes waiting to be encoded.

At each position, the encoder searches the search buffer for the longest match with the start of
the lookahead. It then emits a token:

```text
(offset, length, nextChar)
```

meaning "copy `length` bytes starting `offset` bytes back, then output `nextChar` literally". If
nothing matches, it emits `(0, 0, nextChar)` — a pure literal. The window then slides forward by
`length + 1`.

The decoder needs no dictionary file: it rebuilds the output byte by byte, and a copy instruction
reads from output it has already produced. A match may even overlap itself — copying with offset 1
repeats the last byte, which is how runs are encoded.

## Worked example

Encode `ABCABCABCABD` (12 characters) with a generous window:

| Position | Lookahead starts | Longest match in window | Token        |
|----------|------------------|-------------------------|--------------| | 0        | `ABCABC...`
| none (empty window)     | `(0,0,'A')`  | | 1        | `BCABC...`       | none
| `(0,0,'B')`  | | 2        | `CABC...`        | none                   | `(0,0,'C')`  | | 3
| `ABCABCABD`      | `ABCABCAB` at offset 3  | `(3,8,'D')`  |

At position 3 the lookahead is `ABCABCABD`. The window contains `ABC`, and because copying may
overlap, offset 3 keeps producing `ABCABCAB...` for as long as it matches: 8 bytes match
(`ABCABCAB`), then `D` breaks the run and becomes the token's literal. Four tokens describe 12
characters.

Decoding `(3, 8, 'D')` after outputting `ABC`: copy 8 bytes starting 3 back — the source grows as
we copy, yielding `ABCABCAB` — then append `D`. Result: `ABCABCABCABD`, exactly the input.

An even smaller case: `ABABABAB` encodes as `(0,0,'A')`, `(0,0,'B')`, then `(2,5,'B')`. Three
tokens for 8 characters.

## C# implementation sketch

A naive encoder that searches the whole window at every position:

```csharp
public record Token(int Offset, int Length, char Next);

public static IEnumerable<Token> Encode(string input, int window = 32)
{
    int pos = 0;
    while (pos < input.Length)
    {
        int bestOffset = 0, bestLength = 0;
        int start = Math.Max(0, pos - window);
        for (int s = start; s < pos; s++)
        {
            int len = 0;
            // Compare against the would-be output, so matches may
            // overlap themselves; reserve one char for the literal.
            while (len < input.Length - pos - 1 &&
                   input[pos + len - (pos - s)] == input[pos + len])
                len++;
            if (len > bestLength) { bestLength = len; bestOffset = pos - s; }
        }
        char next = input[pos + bestLength];
        yield return new Token(bestOffset, bestLength, next);
        pos += bestLength + 1;
    }
}
```

Real encoders replace the brute-force search with hash chains over 3-byte sequences, which is
where most of the engineering in gzip/LZ4 lives: compression speed is mostly "how hard do we look
for matches", while decompression stays a fast memory copy either way.

## Complexity, use cases, and pitfalls

- Decoding is O(n) with tiny constants — just copies. That asymmetry
  (slow encode, fast decode) is why LZ77-family formats dominate.
- Window size caps how far back a match can reach: DEFLATE's 32 KB window
  cannot reference a repeat 100 KB earlier; Zstandard allows far larger.
- Minimum match length matters. A token costs several bytes, so matches
  shorter than about 3 bytes usually lose money and are emitted as literals.
- Tokens still need bit-level packing (Huffman coding in DEFLATE) to reach
  good ratios; raw `(offset, length, char)` triples are bulky.
- Overlapping copies must be done byte by byte, not with a block copy that
  reads stale data — the classic decoder bug.

## Key Takeaways

- LZ77 replaces repeated sequences with `(offset, length, nextChar)`.
- The "dictionary" is the already-decoded output — nothing extra to store.
- Overlapping matches encode runs and periodic patterns compactly.
- Decoding is a fast O(n) copy loop; encoding speed depends on match search.
- DEFLATE, LZ4, Snappy and Zstandard are all LZ77 descendants.
