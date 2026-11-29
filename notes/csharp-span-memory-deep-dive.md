# Span<T> and Memory<T> Deep Dive

`Span<T>` and `Memory<T>` let you work with contiguous memory — arrays, stack buffers, string slices, native memory — through one uniform, allocation-free view. They are the reason modern .NET can parse, copy, and slice data without allocating a new array for every operation.

## Span<T>: A Window Over Memory

A `Span<T>` is a lightweight view (a pointer plus a length) over some contiguous memory. Slicing it costs nothing: no copy, no allocation.

```csharp
int[] numbers = { 10, 20, 30, 40, 50 };
Span<int> span = numbers;          // view over the whole array
Span<int> middle = span.Slice(1, 3); // 20, 30, 40 — same memory
middle[0] = 99;                    // writes through to numbers[1]
Console.WriteLine(numbers[1]);     // 99
```

Spans also wrap strings without allocating. `ReadOnlySpan<char>` over a string lets you parse substrings with zero allocation:

```csharp
ReadOnlySpan<char> text = "order-12345-pending".AsSpan();
int firstDash = text.IndexOf('-');
int secondDash = text.Slice(firstDash + 1).IndexOf('-') + firstDash + 1;
ReadOnlySpan<char> id = text.Slice(firstDash + 1, secondDash - firstDash - 1);
Console.WriteLine(id.ToString()); // 12345 — the only allocation is the final ToString()
```

## stackalloc: Buffers on the Stack

`stackalloc` creates a span over stack memory — no heap allocation, no GC pressure, freed automatically when the method returns:

```csharp
Span<byte> buffer = stackalloc byte[256];
Random.Shared.NextBytes(buffer);
int checksum = 0;
foreach (var b in buffer) checksum += b;
```

Use it for small, short-lived buffers. As a rule of thumb, keep `stackalloc` under a few hundred bytes in library code and under ~1 KB in application code — the stack is small (1 MB by default per thread) and a large `stackalloc` in a loop or a recursive method can overflow it. For variable or larger sizes, rent from `ArrayPool<T>` instead.

## Memory<T>: The Async-Friendly Cousin

`Span<T>` is a `ref struct`, which means it can only live on the stack. It cannot be stored in a field, captured by a lambda, used in an `async` method across an `await`, or returned from a method. `Memory<T>` is the heap-safe counterpart: it owns or wraps memory and can be stored, passed around, and awaited over. Call `.Span` on it when you need to work with the contents:

```csharp
async Task<int> CountVowelsAsync(Memory<char> text)
{
    await Task.Delay(10); // Memory<T> survives the await; Span<T> could not
    int count = 0;
    foreach (var c in text.Span)
        if ("aeiouAEIOU".Contains(c)) count++;
    return count;
}
```

The classic pattern is `ReadOnlyMemory<byte>` for a request body that is read once and processed later, and `IMemoryOwner<T>` (from `MemoryPool<T>.Shared.Rent`) when the lifetime is managed by the caller.

## ArrayPool Interplay

Renting a buffer and slicing it with a span is the standard zero-allocation loop pattern:

```csharp
var pool = ArrayPool<byte>.Shared;
byte[] rented = pool.Rent(4096);
try
{
    Span<byte> buffer = rented.AsSpan(0, 4096);
    // fill and process buffer without any allocation
}
finally
{
    pool.Return(rented); // always return, even on exception
}
```

Renting is cheap but not free — for tiny, short-lived buffers `stackalloc` wins; for large or long-lived ones the pool wins. Never return a span that points into a rented array after the array has been returned to the pool.

## Common Pitfalls

- **No heap capture:** `Span<T>` cannot be a field, an array element, a generic type argument, or captured in a lambda/`async` method. The compiler enforces this — when it complains, switch to `Memory<T>`.
- **Dangling stack spans:** never return a `stackalloc` span from a method; the stack frame is gone and the memory is invalid. Return an array or `Memory<T>` instead.
- **Slicing out of range:** `Slice` throws `ArgumentOutOfRangeException` on bad bounds — validate lengths before slicing untrusted input.
- **String spans are read-only:** a `ReadOnlySpan<char>` over a string cannot mutate it; strings are immutable and the runtime relies on that.

## Key Takeaways

- `Span<T>` is a zero-allocation window over contiguous memory; slicing it copies nothing and allocates nothing.
- `stackalloc` gives stack buffers for small, short-lived work — fast, but keep sizes modest and never return the span.
- `Span<T>` is a `ref struct` and cannot cross an `await` or live on the heap; `Memory<T>` is the storable, awaitable version.
- Pair spans with `ArrayPool<T>` for large buffers: rent, slice with `AsSpan`, and always return the array in a `finally`.
- Parse strings with `ReadOnlySpan<char>` to avoid substring allocations in hot paths.
