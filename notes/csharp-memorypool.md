# MemoryPool<T> and IMemoryOwner<T>: Renting Memory Without GC Pressure

Allocating a fresh `byte[]` for every request creates garbage the collector
must later clean up, and large arrays (85,000 bytes or more) land on the
Large Object Heap, which is expensive to collect. Pooling solves this: rent a
buffer, use it, return it for the next caller. `ArrayPool<T>` pools raw
arrays; `MemoryPool<T>` pools `Memory<T>` blocks wrapped in an owner object
that knows how to return them.

## Renting from MemoryPool

```csharp
using System.Buffers;

static void ProcessRequest()
{
    using IMemoryOwner<byte> owner = MemoryPool<byte>.Shared.Rent(4096);
    Memory<byte> buffer = owner.Memory;
    Span<byte> span = buffer.Span;

    span[0] = 0xFF;
    int written = WriteHeader(span);
    Send(buffer.Slice(0, written));
} // owner.Dispose() returns the buffer to the pool here
```

`Rent(minimumBufferSize)` guarantees at least the requested size; the actual
buffer may be larger, so always slice to the length you use and never assume
`buffer.Length` equals your request. The `using` is the whole contract:
disposing the owner hands the memory back.

## MemoryPool vs ArrayPool

```csharp
byte[] array = ArrayPool<byte>.Shared.Rent(4096);
try
{
    // use array.AsSpan(0, count)
}
finally
{
    ArrayPool<byte>.Shared.Return(array);
}
```

- `ArrayPool<T>` returns a plain `T[]`; you must remember to `Return` it,
  typically in a `finally`. It is the lower-overhead option.
- `MemoryPool<T>` returns an `IMemoryOwner<T>` whose `Dispose` returns the
  buffer, which fits `using` and async code better because `Memory<T>` (unlike
  `Span<T>`) can be stored in fields and used across `await` points.
- `MemoryPool<T>.Shared` is built on top of the shared array pool.

Choose `ArrayPool` in tight synchronous loops, `MemoryPool` when the buffer
must travel through async methods or be handed to an API that takes
`Memory<T>`/`ReadOnlyMemory<T>`, such as `Socket.SendAsync(Memory<byte>)`.

## Worked Example: Why Pooling Matters

A service handling 10,000 requests per second, each allocating a 4 KiB
buffer, allocates 10,000 × 4,096 = 40,960,000 bytes ≈ 39 MiB of garbage every
second. With pooling, a handful of buffers circulate instead and allocation
drops to nearly zero after warm-up. The same math is why `System.IO.Pipelines`
and ASP.NET Core rent buffers everywhere internally.

## Ownership Rules

- After `Dispose`, the buffer may be rented by someone else immediately;
  touching it afterwards is a use-after-return bug that corrupts other work.
- Do not dispose twice, and do not return an `ArrayPool` array you did not rent.
- `Return(array, clearArray: true)` zeroes the buffer; do this when it held
  secrets, because the next renter can read whatever you left behind.
- Rented buffers are not zero-initialized by default — never assume clean data.

```csharp
ArrayPool<byte>.Shared.Return(array, clearArray: true); // held a token
```

## Common Pitfalls

- Forgetting to dispose/return, which silently defeats pooling (the GC still
  collects the buffer eventually, so it is a performance bug, not a leak).
- Keeping a `Span<T>` from rented memory across an `await`; use `Memory<T>`
  and take `.Span` only in synchronous stretches.
- Assuming the rented length equals the requested length and sending the
  whole buffer, leaking stale bytes from a previous renter.
- Pooling tiny, short-lived allocations where pooling overhead exceeds the
  allocation it saves; pool buffers, not small objects.
- Returning a buffer while an async operation is still using it.

## Key Takeaways

- Pooling reuses buffers to cut GC pressure, especially for large arrays.
- `MemoryPool<T>.Shared.Rent` returns an `IMemoryOwner<T>`; dispose to return.
- `ArrayPool<T>` is leaner; `MemoryPool<T>` suits async and `Memory<T>` APIs.
- Rented buffers may be larger than requested and are not zeroed.
- Clear buffers that held sensitive data before returning them.
