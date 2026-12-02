# stackalloc in C#

`stackalloc` allocates a block of memory on the current stack frame instead
of the heap, and returns it as a `Span<T>`. The memory is freed
automatically when the method returns — no GC, no `Dispose`, no pooling
boilerplate. It exists for small, short-lived buffers in hot paths: parsing
a number into a scratch buffer, formatting a short string, or a temporary
array inside a tight loop.

```csharp
Span<int> buffer = stackalloc int[8];
for (int i = 0; i < buffer.Length; i++)
    buffer[i] = i * i;
// buffer: 0, 1, 4, 9, 16, 25, 36, 49 — freed when this method returns.
```

The `Span<int>` here points at stack memory. Nothing was allocated on the
heap, so the garbage collector never sees it.

## The Size Arithmetic

`stackalloc` takes a *count*, not a byte size — the byte cost is count ×
`sizeof(T)`:

| Expression | Bytes on the stack |
|---|---|
| `stackalloc int[256]` | 256 × 4 = 1,024 bytes |
| `stackalloc double[128]` | 128 × 8 = 1,024 bytes |
| `stackalloc byte[1024]` | 1,024 bytes |
| `stackalloc char[512]` | 512 × 2 = 1,024 bytes |

The default stack size for a thread-pool thread is 1 MB (1,048,576 bytes).
A 1 KB buffer is 1,024 / 1,048,576 ≈ 0.1% of that stack — negligible. An
8 KB buffer is 8,192 / 1,048,576 ≈ 0.78% — still small. The danger is not
one buffer; it is a large buffer, a buffer inside a recursive method, or a
buffer inside a loop that the JIT cannot prove is bounded.

The rule of thumb used by the .NET libraries themselves: keep
`stackalloc` buffers small (a few hundred bytes to a few KB) and fall back
to the heap — `new T[n]` or `ArrayPool<T>.Shared.Rent(n)` — for anything
larger or any length that comes from untrusted input.

## stackalloc in a Loop Is a Trap

`stackalloc` inside a loop allocates fresh stack space on *every*
iteration, and the memory is only released when the enclosing method
returns — not at the end of the iteration:

```csharp
// BUG: 10,000 iterations × 1 KB = ~10 MB of stack in one method call.
for (int i = 0; i < 10_000; i++)
{
    Span<byte> scratch = stackalloc byte[1024];
    Process(scratch);
}
```

The compiler warns about this (CA2014: "do not use stackalloc in loops").
Hoist the buffer out of the loop, or rent from `ArrayPool<T>`:

```csharp
Span<byte> scratch = stackalloc byte[1024]; // allocated once
for (int i = 0; i < 10_000; i++)
    Process(scratch);
```

## The Cardinal Rule: It Must Not Escape

Stack memory dies with the method. A `Span<T>` that points at it must
never be returned, stored in a field, captured by a lambda, or used after
an `await`:

```csharp
// DOES NOT COMPILE: cannot return a stackalloc span from a method.
Span<int> Bad()
{
    Span<int> buffer = stackalloc int[16];
    return buffer; // error CS8352: cannot use local in this context
}
```

The compiler enforces this with `ref struct` rules — `Span<T>` is a `ref
struct`, so it cannot be a field, a captured variable, or cross an `await`
boundary. If the code compiles, the span cannot escape. But the compiler
cannot protect you from *manual* escape: copying the span's pointer into
an `IntPtr` and using it later is undefined behaviour and will corrupt
memory. Do not do it.

## stackalloc vs ArrayPool vs new

| Approach | Allocation | Lifetime | Best for |
|---|---|---|---|
| `stackalloc T[n]` | None (stack) | Current method only | Tiny buffers (< ~1–4 KB) in hot paths |
| `ArrayPool<T>.Shared.Rent(n)` | None if pooled | Until `Return` is called | Medium buffers, reused across calls |
| `new T[n]` | Heap | GC-managed | Anything that must escape the method |

A realistic pattern that combines all three — stack for the common case,
pool for the large case:

```csharp
public static string FormatHex(ReadOnlySpan<byte> bytes)
{
    const int StackLimit = 256; // 256 bytes -> 512 hex chars, small enough
    Span<char> buffer = bytes.Length * 2 <= StackLimit
        ? stackalloc char[bytes.Length * 2]
        : new char[bytes.Length * 2];

    for (int i = 0; i < bytes.Length; i++)
    {
        buffer[i * 2] = "0123456789ABCDEF"[bytes[i] >> 4];
        buffer[i * 2 + 1] = "0123456789ABCDEF"[bytes[i] & 0xF];
    }
    return new string(buffer);
}
```

The threshold matters: `bytes.Length * 2 <= 256` means at most 128 input
bytes take the stack path; anything larger takes the heap path. The caller
never knows which one ran.

## stackalloc With Initializers

Since C# 7.3 you can initialize a stack buffer inline, which reads like a
literal array but allocates nothing on the heap:

```csharp
Span<int> primes = stackalloc int[] { 2, 3, 5, 7, 11, 13 };
int sum = 0;
foreach (int p in primes) sum += p;
// sum = 2+3+5+7+11+13 = 41
```

This is the idiomatic way to write a small constant table inside a method
— the values live on the stack, the code reads like an array literal, and
there is no static field to maintain.

## Where It Shows Up in Real Code

- `int.TryParse` and friends take a `Span<char>`; formatting a number
  into a `stackalloc char[32]` buffer avoids a string allocation.
- `string.Create` with a `stackalloc` scratch buffer for short formatted
  output.
- Cryptographic code hashes into a `stackalloc byte[32]` buffer for a
  SHA-256 digest (32 bytes — exactly one digest, no allocation).
- `Span<T>.Slice` and `CopyTo` over a stack buffer when parsing a
  protocol frame or a fixed-size record.

In every case the pattern is the same: the buffer is small, it is used
immediately, and it never leaves the method.

## Key Takeaways

- `stackalloc T[n]` allocates `n × sizeof(T)` bytes on the stack — for
  example `stackalloc int[256]` is 256 × 4 = 1,024 bytes — and it is freed
  when the method returns, with no GC involvement.
- The default thread stack is 1 MB, so a 1 KB buffer is ~0.1% of it; the
  risk is large buffers, recursion, and `stackalloc` inside loops (the
  compiler warns with CA2014).
- A stack span must never escape the method: it cannot be returned,
  stored, or used across `await`, and the compiler enforces this through
  `ref struct` rules.
- Use `stackalloc` for tiny buffers in hot paths, `ArrayPool<T>` for
  medium reusable buffers, and `new T[n]` for anything that must outlive
  the method.
- A common pattern is a stack fast path with a heap fallback, gated on a
  small size threshold (for example 256 bytes).
