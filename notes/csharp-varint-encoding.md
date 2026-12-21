# Varint Encoding: LEB128 and ZigZag in C#

A varint stores small numbers in few bytes and large numbers in more, instead of
always spending 4 or 8 bytes. Protocol Buffers uses unsigned LEB128: the value is
split into 7-bit groups, least significant first, top bit as continuation flag.

## How unsigned LEB128 works

Each byte carries 7 bits of payload. If the most significant bit (0x80) is set, another
byte follows; if it is clear, this is the last byte. Groups are little-endian: the
first byte holds bits 0–6, the second bits 7–13, and so on.

- Values 0–127 fit in one byte; up to 16,383 (2^14 - 1) in two bytes. A 32-bit value
  needs at most 5 bytes; a 64-bit value at most 10.

## Worked examples

Encoding 300:

```text
300 in binary        = 10 0101100        (9 bits)
low 7 bits           = 0101100 = 44      -> byte 0x80 | 44 = 0xAC (continuation set)
remaining bits       = 10 = 2            -> byte 0x02
300 encodes as       = AC 02
```

Decoding reverses it: `(0xAC & 0x7F) | (0x02 << 7)` = `44 | 256` = 300. Correct.

Encoding 16,384 (= 2^14):

```text
16384 in binary      = 1 0000000 0000000 (15 bits)
group 1 (bits 0-6)   = 0000000 -> 0x80
group 2 (bits 7-13)  = 0000000 -> 0x80
group 3 (bit 14)     = 0000001 -> 0x01
16384 encodes as     = 80 80 01
```

Note how the boundary works: 16,383 is `FF 7F` (two full groups), and one more pushes
into a third byte.

## Signed values: ZigZag first

LEB128 is defined for unsigned values. Naively casting a negative `int` to `uint`
makes -1 into 4,294,967,295, which always costs 5 bytes. ZigZag encoding fixes this by
interleaving negative and positive numbers so small magnitudes stay small:

```text
 0 -> 0      -1 -> 1       1 -> 2
-2 -> 3       2 -> 4      -3 -> 5
```

The formulas are `encode(n) = (n << 1) ^ (n >> 31)` and
`decode(u) = (u >> 1) ^ -(u & 1)`, using an arithmetic right shift so the sign bit
spreads. Check: for n = -2, `(-2 << 1) = -4` and `(-2 >> 31) = -1`, so
`-4 ^ -1 = 3`. Correct. Protobuf uses this for its `sint32`/`sint64` types, while plain
`int32`/`int64` fields pay the full 10 bytes for negative values — a classic gotcha.

## Encoding and decoding in C#

`System.Buffers.Binary.BinaryPrimitives` has no varint helpers, so the loop is usually
written by hand (or via `System.IO.BinaryWriter.Write7BitEncodedInt`, which writes
exactly this format and pairs with `BinaryReader.Read7BitEncodedInt`):

```csharp
static void WriteVarint(Stream stream, ulong value)
{
    while (value >= 0x80)
    {
        stream.WriteByte((byte)(value | 0x80)); // low 7 bits + continuation
        value >>= 7;
    }
    stream.WriteByte((byte)value);
}

static ulong ReadVarint(Stream stream)
{
    ulong result = 0;
    int shift = 0;
    while (true)
    {
        int b = stream.ReadByte();
        if (b < 0) throw new EndOfStreamException();
        result |= (ulong)(b & 0x7F) << shift;
        if ((b & 0x80) == 0) return result;
        shift += 7;
        if (shift >= 64) throw new InvalidDataException("Varint too long.");
    }
}
```

The length guard matters: a hostile stream of endless `0xFF` bytes would otherwise
loop forever or overflow silently.

## Where varints are used

Protocol Buffers uses varints for all integer field types and length prefixes; DWARF,
WebAssembly, and SQLite use LEB128 variants too. The trade-off: excellent compression
when values are small (lengths, counts, ids), slightly larger than fixed-width when
values are uniformly huge, and no random access within a value.

## Key Takeaways

- Unsigned LEB128: 7 payload bits per byte, little-endian groups, top bit = "more
  bytes follow".
- 300 encodes as `AC 02`; 16,384 encodes as `80 80 01`.
- ZigZag maps signed values to unsigned so small negatives stay short: -1 → 1, 1 → 2,
  -2 → 3.
- Always cap the byte count when decoding untrusted input.
