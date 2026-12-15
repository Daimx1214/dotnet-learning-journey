# Inline Arrays in C# 12

Sometimes you need a small fixed-size buffer that lives inside a struct —
no heap allocation, no separate array object — but you still want to index
it and pass it around as a `Span<T>`. C# 12 inline arrays give exactly
that: a struct the compiler treats as a fixed-length array.

## Declaring One

```csharp
using System.Runtime.CompilerServices;

[InlineArray(8)]
public struct EightDoubles
{
    private double _element0;   // exactly ONE field; its type is the element type
}
```

The rules are strict: the type must be a struct, it must contain a single
instance field, and the attribute argument is the fixed length. The field
name does not matter (`_element0` is the convention the BCL uses).

## Using It Like an Array

```csharp
var buffer = new EightDoubles();
for (int i = 0; i < 8; i++)
    buffer[i] = i * 1.5;               // indexer works

double sum = 0;
foreach (double d in buffer)           // foreach works
    sum += d;
Console.WriteLine(sum);                // 42

Span<double> span = buffer;            // implicit conversion to Span<T>
ReadOnlySpan<double> ro = buffer;      // ... and ReadOnlySpan<T>
span.Sort();                           // all Span APIs become available
```

Worked numbers: the values are 0, 1.5, 3, ... 10.5, an arithmetic series
summing to 1.5 × (0+1+...+7) = 1.5 × 28 = 42 (verified). The struct itself
occupies 8 × 8 = 64 bytes inline wherever it is stored — on the stack as a
local, or inside another struct/class — with no array header and no GC
tracking for the elements.

## Where the BCL Uses Them

Inline arrays exist mainly so the runtime and libraries can build
allocation-free primitives: small buffers inside `ValueTask`, formatting
helpers, and cryptographic scratch space all use them internally. Your own
uses are similar: a fixed-size ring of recent samples, a 4×4 matrix, a
16-byte hash digest stored by value:

```csharp
[InlineArray(16)]
public struct HashDigest { private byte _element0; }
```

## Inline Array vs Fixed-Size Buffer

The older `fixed` buffer requires an unsafe context and only supports
built-in primitive element types; you get a raw pointer, not a span. Inline
arrays are safe code, work with any element type (including references,
e.g. `[InlineArray(4)] struct FourStrings { private string _e; }`), and
convert cleanly to `Span<T>`, which is the modern currency for buffer APIs.

## Pitfalls

- **It is a value type.** Assigning or passing it copies all elements.
  Pass by `ref`/`in` when the buffer is large or mutation must be visible.
- **No LINQ directly.** There is no `IEnumerable<T>` implementation; convert
  to a span and use span-based helpers, or copy to an array if you truly
  need LINQ.
- **Length is compile-time fixed** and there is no `.Length` property on the
  struct itself — go through the span (`((Span<double>)buffer).Length`) or
  just use the known constant.
- **Boxing loses the magic.** Storing it in an `object` or interface boxes a
  copy; keep it as the concrete struct type.

## Key Takeaways

- `[InlineArray(n)]` on a single-field struct creates a fixed-size,
  allocation-free buffer usable through an indexer, `foreach`, and spans.
- It replaces unsafe `fixed` buffers with safe, span-friendly code.
- Remember it copies by value and has no LINQ surface — convert to
  `Span<T>` for real work.
