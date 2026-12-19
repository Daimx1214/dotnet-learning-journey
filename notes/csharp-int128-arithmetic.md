# Int128 and UInt128 in .NET

.NET 7 added `System.Int128` and `System.UInt128`: signed and
unsigned 128-bit integers with the usual arithmetic operators,
parsing, and formatting. Before that, values wider than `long`
meant dropping to `System.Numerics.BigInteger`, with heap
allocations and arbitrary-precision overhead. `Int128` is a plain
value type — 16 bytes, no allocation.

## Range

```text
Int128.MinValue  = -170141183460469231731687303715884105728
Int128.MaxValue  =  170141183460469231731687303715884105727   (2^127 - 1, 39 digits)
UInt128.MaxValue =  340282366920938463463374607431768211455   (2^128 - 1)
```

For scale, `long.MaxValue` is about 9.22 × 10^18 (19 digits).
`Int128` gives roughly 1.7 × 10^38, so overflow stops being a
practical concern for most counting and accumulation workloads.

## When to Use It

- **Wide accumulators:** summing many 64-bit values (byte counts,
  nanosecond timestamps, financial totals) where a `long` total
  could overflow but `BigInteger` is overkill.
- **Money in minor units:** storing amounts as integer cents in an
  `Int128` leaves enormous headroom for multiplication, such as
  price × quantity × exchange-rate scaling, before rounding back.
- **128-bit identifiers and hashing:** GUID-sized values, IPv6
  addresses, and the output of 128-bit hash functions can be held
  and compared as a single integer instead of two `ulong` halves.
- **Intermediate math:** `(Int128)a * b` where `a` and `b` are
  `long` values gives an exact product that would overflow 64 bits,
  a common need in fixed-point and ratio calculations.

## Using It

`Int128` implements the generic-math interfaces (`INumber<Int128>`
and friends), so it works with generic numeric code, and it has the
expected `Parse`/`TryParse` and `ToString` with format providers:

```csharp
Int128 a = Int128.Parse("170141183460469231731687303715884105727");
Int128 product = (Int128)long.MaxValue * 1_000_000; // exact, no overflow
Console.WriteLine(product.ToString("N0"));          // grouped digits

if (UInt128.TryParse(userInput, out UInt128 value))
{
    Console.WriteLine(value >> 64); // high 64 bits
}
```

Checked arithmetic works as usual: in a `checked` context, overflow
throws `OverflowException` instead of wrapping.

## Performance Notes

Most CPUs have no native 128-bit integer instructions (x64 has a
64×64→128 multiply, but not full 128-bit add/divide as single
instructions), so the runtime implements `Int128` in software as a
pair of 64-bit halves. Addition and subtraction are a few
instructions and fast; multiplication is slower; division and
modulo are notably expensive. It is still far cheaper than
`BigInteger` for fixed-size work because there is no allocation and
no arbitrary-length loops. Rule of thumb: use `long` when it fits,
`Int128` when it might not, and `BigInteger` only when the size is
genuinely unbounded.

## Key Takeaways

- `Int128`/`UInt128` (.NET 7+) are 16-byte value types with a range
  up to about 1.7 × 10^38 — no allocation, unlike `BigInteger`.
- Good fits: wide accumulators, money in minor units, GUID-sized
  identifiers and hashes, and exact 64×64-bit intermediate products.
- Parsing, formatting, shifts, and generic-math interfaces all work
  as expected; `checked` overflow throws.
- Arithmetic is software-implemented from 64-bit halves: add/subtract
  are cheap, division is expensive, so do not use it where `long`
  already fits.
