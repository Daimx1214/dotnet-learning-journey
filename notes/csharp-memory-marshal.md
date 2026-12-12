# MemoryMarshal in .NET

`System.Runtime.InteropServices.MemoryMarshal` is a low-level helper
for reinterpreting memory without copying. It works on spans and
references, is used heavily inside the runtime and serializers, and
can break type safety if used carelessly.

## AsBytes and Cast

`MemoryMarshal.AsBytes` views a span of unmanaged values as bytes,
and `MemoryMarshal.Cast` reinterprets one unmanaged element type as
another. Neither copies data.

```csharp
using System.Runtime.InteropServices;

int[] numbers = { 1, 2, 3, 4 };
Span<byte> bytes = MemoryMarshal.AsBytes(numbers.AsSpan());
Console.WriteLine(bytes.Length); // 16, because 4 ints x 4 bytes

Span<short> shorts = MemoryMarshal.Cast<int, short>(numbers);
Console.WriteLine(shorts.Length); // 8
```

`Cast` truncates the length when the byte count is not divisible by
the target element size, dropping the trailing partial element.

## GetReference and Unsafe Access

`MemoryMarshal.GetReference` returns a reference to the first element
of a span, which pairs with `Unsafe.Add` for fast indexed access
without bounds checks. For an empty span it returns a null reference,
so dereferencing it is invalid.

```csharp
ReadOnlySpan<char> text = "hello";
ref readonly char first = ref MemoryMarshal.GetReference(text);
Console.WriteLine(first); // h
```

`MemoryMarshal.CreateSpan` and `CreateReadOnlySpan` build a span from
a reference and a length; the caller must guarantee that the memory
is valid for that whole length.

## Reading and Writing Structs

`MemoryMarshal.Read<T>` and `Write<T>` copy an unmanaged struct to or
from a byte span, which is handy for binary protocols.

```csharp
Span<byte> buffer = stackalloc byte[8];
MemoryMarshal.Write(buffer, 1234567890123L);
long value = MemoryMarshal.Read<long>(buffer);
Console.WriteLine(value); // 1234567890123
```

These respect machine endianness, so use `BinaryPrimitives` instead
when the wire format fixes a byte order.

## Pitfalls and When to Use

- Only unmanaged types are allowed; reference types will not compile
  in `AsBytes` or `Cast`, which is a useful safety net.
- Reinterpreted views alias the same memory: writing through one view
  changes the other, and misaligned access can be slow or fault on
  some architectures.
- `GetReference` on an empty span gives a null reference; check
  length before use.
- Lifetimes are your responsibility: a span built from a reference
  can outlive the data it points to if you are not careful.
- Reach for it in parsers, serializers, and interop; prefer safe span
  APIs in ordinary application code.

## Key Takeaways

- `MemoryMarshal` reinterprets memory in place, without copies.
- `AsBytes` and `Cast` convert between unmanaged element types.
- `GetReference` enables bounds-check-free access patterns.
- Endianness is the machine's; use `BinaryPrimitives` for wire formats.
- Powerful but unsafe: reserve it for performance-critical code.
