# ArrayPool in C#

Allocating a fresh `byte[]` for every request puts pressure on
the garbage collector: short-lived large arrays are promoted to
the large object heap, where collection is expensive. `ArrayPool<T>`
rents reusable arrays from a shared pool, so hot paths can avoid
allocating entirely.

## Renting and Returning

The contract is simple: rent, use, return. The rented array is
always at least as large as requested, never exactly the size.

```csharp
using System.Buffers;

byte[] buffer = ArrayPool<byte>.Shared.Rent(1024); // length >= 1024
try
{
    // Use buffer[..1024] only — the rest is not yours to assume.
    int read = stream.Read(buffer, 0, 1024);
    Process(buffer.AsSpan(0, read));
}
finally
{
    ArrayPool<byte>.Shared.Return(buffer);
}
```

Always return in a `finally` block. A rented array that is never
returned is a leak from the pool's point of view: the pool keeps
allocating fresh arrays until its per-bucket cap, and then every
rent allocates anyway, defeating the purpose.

## Rent Size Guarantees

`Rent(n)` returns an array whose `Length` is **at least** `n`.
The pool rounds up to the next power of two (for the shared pool),
so `Rent(1000)` typically returns an array of length 1024. Never
assume `Length == n`; track the logical length yourself and slice
with `AsSpan(0, n)`. The extra capacity is uninitialized scratch
space, not part of your data.

```csharp
char[] rented = ArrayPool<char>.Shared.Rent(100);
Console.WriteLine(rented.Length); // 128 on the shared pool — not 100
ArrayPool<char>.Shared.Return(rented);
```

For very large requests (above roughly 1 MB) the pool may return a
freshly allocated array instead of a pooled one, because keeping
huge arrays in the pool wastes memory. The API contract stays the
same; only the reuse benefit disappears.

## A Realistic Parsing Example

Parsing a length-prefixed message stream is a textbook use case:
each message rents a buffer sized to its payload, parses it, and
returns the buffer before reading the next message.

```csharp
using System.Buffers;
using System.Text;

static string ReadMessage(Stream stream)
{
    // 4-byte little-endian length prefix.
    byte[] header = ArrayPool<byte>.Shared.Rent(4);
    try
    {
        stream.ReadExactly(header, 0, 4);
        int length = BitConverter.ToInt32(header, 0);
        if (length is <= 0 or > 1_000_000)
            throw new InvalidDataException($"Bad message length: {length}");

        byte[] body = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            stream.ReadExactly(body, 0, length);
            return Encoding.UTF8.GetString(body, 0, length);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(body);
        }
    }
    finally
    {
        ArrayPool<byte>.Shared.Return(header);
    }
}
```

The two nested `try/finally` blocks look verbose, but each one
guards a different rent. Without them, an exception mid-message
would leak the buffer. In .NET 8 and later, `ArrayPool<T>.Shared`
is the only pool most code needs; create a custom pool with
`ArrayPool<T>.Create()` only when you need a different maximum
array length or bucket count.

## Pitfalls

**Not clearing sensitive data.** A returned array keeps its
contents. The next renter sees the old bytes. For secrets, pass
`clearArray: true` to `Return`, or zero the span yourself:

```csharp
ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
```

Clearing costs a memory write over the whole array, so only pay
for it when the data is sensitive.

**Returning twice.** Returning the same array twice corrupts the
pool: two renters can receive the same array and overwrite each
other's data. The pool does not track this, and the failure shows
up far from the cause. Return exactly once, and never use the
array after returning it — treat it as gone.

**Holding a rented array too long.** Renting a buffer and storing
it in a long-lived object pins pool capacity. If the data must
outlive the operation, copy it into a fresh array owned by the
caller and return the rented one immediately.

**Renting tiny arrays.** For a handful of bytes, a stack
`Span<T>` or a plain local array is cheaper than a pool round
trip. The pool pays off for buffers of hundreds of bytes and up,
or in tight loops where the allocation rate is the bottleneck.

## Key Takeaways

- `ArrayPool<T>.Shared.Rent(n)` returns an array with
  `Length >= n` (usually the next power of two); track the logical
  length yourself with a span slice.
- Always return in a `finally` block, exactly once, and never
  touch the array after returning it.
- Pass `clearArray: true` to `Return` when the buffer held
  sensitive data, because a returned array keeps its old contents.
- The pool is for short-lived, medium-to-large buffers in hot
  paths; tiny or long-lived buffers are better as stack spans or
  owned arrays.
- Length-prefixed message parsing is a natural fit: rent per
  message, parse, return, repeat.
