# CRC32 Checksums in C#

A cyclic redundancy check (CRC) is a small checksum that detects accidental corruption in data — flipped bits on disk, truncated downloads, noisy transmission. CRC32 produces a 32-bit value and is the variant used by ZIP, PNG, Ethernet, and gzip. It is fast and catches all burst errors up to 32 bits, but it is not a security mechanism: anyone can forge data with a matching CRC.

## How the Algorithm Works

CRC treats the message as a polynomial over GF(2) and computes the remainder of dividing it by a fixed generator polynomial. The standard CRC-32 (as in IEEE 802.3) uses the polynomial `0x04C11DB7`, but implementations work with its bit-reflected form, `0xEDB88320`, because processing bits LSB-first is more convenient in software.

Three details define the exact variant, and getting any of them wrong gives a different checksum:

- **Initial value:** the register starts at `0xFFFFFFFF`, not zero.
- **Reflected input/output:** each byte is processed LSB-first using the
  reflected polynomial `0xEDB88320`.
- **Final XOR:** the finished register is XORed with `0xFFFFFFFF` before
  being returned.

The widely used check value confirms an implementation is correct: the CRC32
of the ASCII string `"123456789"` must equal `0xCBF43926`.

## Table-Driven Implementation

Processing one bit at a time is slow, so real implementations precompute a
256-entry table: for each possible byte value, the effect of pushing it
through eight rounds of the polynomial division. The main loop then becomes
one table lookup and one XOR per byte.

```csharp
public static class Crc32
{
    private static readonly uint[] Table = BuildTable();

    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint crc = i;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc & 1) != 0
                    ? (crc >> 1) ^ 0xEDB88320u
                    : crc >> 1;
            table[i] = crc;
        }
        return table;
    }

    public static uint Compute(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (byte b in data)
            crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc ^ 0xFFFFFFFFu;
    }
}

// Check value:
uint check = Crc32.Compute("123456789"u8); // 0xCBF43926
```

The inner expression `(crc ^ b) & 0xFF` picks the table entry for the low
byte of the register XORed with the input byte; `crc >> 8` shifts the rest
of the register down to make room.

## Using System.IO.Hashing

You rarely need to write this yourself. The `System.IO.Hashing` NuGet package
(part of the .NET runtime libraries) provides a hardware-accelerated
implementation:

```csharp
using System.IO.Hashing;

uint crc = Crc32.HashToUInt32(data);          // one-shot
byte[] hash = Crc32.Hash(data);               // 4 bytes, little-endian

var incremental = new Crc32();                // streaming
incremental.Append(chunk1);
incremental.Append(chunk2);
uint total = incremental.GetCurrentHashAsUInt32();
```

The incremental form is useful for large files: feed it chunks from a stream
instead of loading everything into memory. Note the package also offers
`Crc32C` (Castagnoli polynomial `0x1EDC6F41`, used by iSCSI and ext4) — a
different checksum that will not match standard CRC32 values, so pick the
one your file format specifies.

## CRC Is Error Detection, Not Security

CRC32 has only 2^32 possible values, and its math is linear: given a target
checksum, it is trivial to append four crafted bytes that force any desired
CRC. That makes it perfect for detecting accidental corruption and useless
against tampering. When integrity against an attacker matters, use a
cryptographic hash (SHA-256) or, better, an authenticated construction such
as HMAC or a digital signature.

Also remember a matching CRC is strong evidence, not proof: two different
inputs can collide, with probability roughly 1 in 2^32 for random data.

## Key Takeaways

- Standard CRC32 uses reflected polynomial `0xEDB88320`, starts at
  `0xFFFFFFFF`, and XORs the result with `0xFFFFFFFF`.
- The check value `CRC32("123456789") = 0xCBF43926` verifies an
  implementation matches the IEEE variant.
- Table-driven processing turns the inner loop into one lookup per byte;
  `System.IO.Hashing.Crc32` gives you an optimized, streaming version.
- CRC detects accidental corruption; it offers no protection against
  deliberate modification — use SHA-256/HMAC for that.
