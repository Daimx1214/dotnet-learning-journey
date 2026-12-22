# Delta Encoding: Store the Differences

Delta encoding compresses a sequence of numbers by storing the first value in full and then only the difference (delta) between each value and its predecessor. It shines when consecutive values are close together — time series, sorted IDs, timestamps, sensor readings, coordinates — because small differences need fewer bits than the original values. It is a building block inside columnar databases, time-series stores, Git packfiles, and binary serialisation formats.

## How it works

Given values `v0, v1, v2, ...`, store:

```text
v0,  v1 - v0,  v2 - v1,  v3 - v2,  ...
```

Decoding is a running sum: start with `v0`, then keep adding deltas. The transform itself does not shrink anything — the win comes from pairing it with a variable-length integer encoding, so small deltas occupy one byte instead of four or eight.

Two details make that pairing work:

- **Zigzag encoding** maps signed deltas to unsigned ones so small
  magnitudes stay small: 0 → 0, −1 → 1, 1 → 2, −2 → 3, 2 → 4. Without it,
  a delta of −1 would be a huge two's-complement number needing many bytes.
- **Varint encoding** writes an unsigned integer seven bits at a time,
  using the top bit of each byte as a "more bytes follow" flag. Values
  below 128 fit in one byte; below 16,384 in two; and so on.

## Worked example

Take seven readings: `1000, 1002, 1005, 1003, 1010, 1010, 998`.

| Value | Delta from previous | Zigzag | Varint bytes |
|-------|--------------------|--------|--------------|
| 1000  | (stored in full)   | —      | 2            |
| 1002  | +2                 | 4      | 1            |
| 1005  | +3                 | 6      | 1            |
| 1003  | −2                 | 3      | 1            |
| 1010  | +7                 | 14     | 1            |
| 1010  | 0                  | 0      | 1            |
| 998   | −12                | 23     | 1            |

The deltas are `+2, +3, −2, +7, 0, −12`, and the running sum rebuilds the
original exactly: 1000, 1002, 1005, 1003, 1010, 1010, 998. Encoded size is
2 + 1 + 1 + 1 + 1 + 1 + 1 = 8 bytes, versus 7 × 4 = 28 bytes as raw
`int32` values — a 3.5× saving from seven numbers. The first value, 1000,
needs two varint bytes because 1000 ≥ 128 (1000 = 7×128 + 104, so it is
stored as the bytes for 104-with-continuation, then 7).

Sorted data is the extreme case: strictly increasing IDs such as
`5001, 5002, 5003, 5004` become deltas of `1, 1, 1` — one byte each,
however large the IDs grow.

## C# implementation sketch

```csharp
public static IEnumerable<byte> Encode(IReadOnlyList<int> values)
{
    int previous = 0;
    foreach (int value in values)
    {
        int delta = value - previous;
        previous = value;
        uint zigzag = (uint)((delta << 1) ^ (delta >> 31));
        while (zigzag >= 0x80)
        {
            yield return (byte)(zigzag | 0x80);
            zigzag >>= 7;
        }
        yield return (byte)zigzag;
    }
}

public static IEnumerable<int> Decode(IEnumerable<byte> bytes)
{
    int current = 0, shift = 0;
    uint pending = 0;
    foreach (byte b in bytes)
    {
        pending |= (uint)(b & 0x7F) << shift;
        if ((b & 0x80) == 0)
        {
            int delta = (int)(pending >> 1) ^ -(int)(pending & 1);
            current += delta;
            yield return current;
            pending = 0; shift = 0;
        }
        else shift += 7;
    }
}
```

Note the encoder seeds `previous = 0`, so the first value is delta-encoded
against zero too — one uniform code path, no special case.

## Complexity, use cases, and pitfalls

- Encoding and decoding are both O(n) time and O(1) extra space streaming.
- Random access is lost: reaching element `k` means decoding everything
  before it. Formats that need jumps store periodic full "checkpoint"
  values (for example every 128 values) to bound the scan.
- Delta encoding only helps when neighbours are close. Random or wildly
  jumping data produces large deltas and can expand instead of shrink.
- Watch overflow: `value - previous` can overflow a 32-bit `int` when
  values swing between extremes; use `long` arithmetic if that is possible.
- A single corrupted byte corrupts every value after it, because decoding
  is a running sum. Checksums or checkpoints contain the damage.

Typical uses: timestamps in logs and metrics, sorted posting lists in
search indexes, GPS tracks, and delta-compressed updates in sync protocols.

## Key Takeaways

- Store the first value, then differences between neighbours.
- Small deltas plus zigzag and varint encoding give the actual saving.
- Decoding is a prefix sum — O(n), and sequential access only.
- Add periodic checkpoints if you need random access or error containment.
- Best for time series, sorted IDs, and other slowly changing sequences.
