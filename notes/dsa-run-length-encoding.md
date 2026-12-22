# Run-Length Encoding: Compressing Repeated Values

Run-length encoding (RLE) is one of the oldest and simplest compression schemes. Wherever the same
value repeats in a row — a run — it stores the value once together with a count of how many times
it repeats. It is the compression behind fax machines, early bitmap formats like PCX and BMP, and
the first stage of several image codecs. RLE is lossless: decoding reproduces the original
exactly.

## How it works

Scan the input once, grouping consecutive equal values. Each maximal group becomes a pair `(count,
value)`. Decoding expands each pair back into `count` copies of `value`.

```text
Input:   A A A A B B B C C D A A
Runs:    [AAAA] [BBB] [CC] [D] [AA]
Encoded: 4A 3B 2C 1D 2A
```

Two design choices matter in real formats:

- **Count size.** A one-byte count caps a run at 255; longer runs are split
  into several pairs. Wider counts waste bytes on short runs.
- **Literal escapes.** If most data does not repeat, plain pairs double its
  size. Formats like PackBits add a control byte: a positive header means
  "copy the next N literals as-is", a negative one means "repeat the next
  byte". That bounds the worst case to a small overhead instead of 2×.

## Worked example

Encode `AAAABBBCCDAA` (12 characters). The runs are:

| Run   | Count | Value | Encoded | |-------|-------|-------|---------| | AAAA  | 4     | A     |
`4A`    | | BBB   | 3     | B     | `3B`    | | CC    | 2     | C     | `2C`    | | D     | 1
| D     | `1D`    | | AA    | 2     | A     | `2A`    |

Encoded form: `4A3B2C1D2A` — 10 characters for 12 input characters. The saving is modest because
the runs are short; the single `D` actually costs two characters (`1D`) to store one.

Contrast a bitmap row with long flat areas: 20 zeros, 5 ones, 3 zeros is 28 values, encoded as
`20,0  5,1  3,0` — three pairs, 6 bytes if count and value are one byte each. That is the data RLE
was made for: scanned documents, masks, icons, and simple graphics where neighbouring pixels
usually match.

The worst case is alternating data. `ABABABAB` (8 characters) has eight runs of length 1, so naive
RLE emits `1A1B1A1B1A1B1A1B` — 16 characters, exactly double. This is why production formats add
the literal-escape mechanism described above, and why RLE is rarely used alone on text.

## C# implementation sketch

```csharp
public static IEnumerable<(int Count, char Value)> Encode(string input)
{
    int i = 0;
    while (i < input.Length)
    {
        int j = i;
        while (j < input.Length && input[j] == input[i]) j++;
        yield return (j - i, input[i]);
        i = j;
    }
}

public static string Decode(IEnumerable<(int Count, char Value)> runs)
{
    var sb = new System.Text.StringBuilder();
    foreach (var (count, value) in runs)
        sb.Append(value, count);
    return sb.ToString();
}
```

For a byte-oriented format, emit count and value as bytes and split runs longer than 255: a run of
300 zeros becomes `(255, 0)` followed by `(45, 0)`.

## Complexity, use cases, and pitfalls

- Encoding and decoding are O(n) time; decoding output can be much larger
  than the input, so stream it rather than allocating blindly — a tiny
  crafted file claiming huge runs is the classic "zip bomb" shape.
- Compression ratio depends entirely on run length. Average run length
  must exceed 2 for naive pairs to break even.
- RLE only sees exact repeats of one value. It cannot exploit repeated
  patterns like `ABCABCABC` — that is what dictionary methods (LZ77 and
  friends) are for, and real codecs often chain RLE after a transform that
  creates runs, such as the zero-heavy output of a DCT in JPEG.
- Counts must not be ambiguous with data. In text form, `4A` is fine until
  the data itself contains digits; binary pairs or escapes avoid the issue.

## Key Takeaways

- RLE replaces each run of equal values with a `(count, value)` pair.
- It is lossless, O(n), and trivial to implement correctly.
- Long runs compress dramatically; alternating data can double in size.
- Escape/literal modes (PackBits style) bound the worst case.
- Best for bitmaps, masks, and data with long flat stretches.
