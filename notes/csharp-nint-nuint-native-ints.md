# nint and nuint: Native Integers in C#

`nint` and `nuint` are the *native-sized* integer types, introduced in C#
9. They are the same size as a pointer on the target platform: 4 bytes on
32-bit, 8 bytes on 64-bit. On a 64-bit process `nint` behaves like `long`;
on a 32-bit process it behaves like `int`. The code does not change — the
type adapts.

```csharp
nint   offset = 42;              // 4 bytes on x86, 8 bytes on x64
nuint  length = 1_000_000;       // unsigned native int
Console.WriteLine(nint.Size);   // 8 on a 64-bit process
```

They exist for one reason: interop. Native APIs speak in pointer-sized
integers (`intptr_t`, `size_t`, `ssize_t`), and before `nint` the only way
to express them was `IntPtr` / `UIntPtr`, which are awkward — no
arithmetic operators, no implicit conversions from `int`, and no
participation in generic math.

## Platform Size and Ranges

| Platform | `nint` size | `nint` range | `nuint` range |
|---|---|---|---|
| 32-bit | 4 bytes | −2,147,483,648 to 2,147,483,647 | 0 to 4,294,967,295 |
| 64-bit | 8 bytes | −9,223,372,036,854,775,808 to 9,223,372,036,854,775,807 | 0 to 18,446,744,073,709,551,615 |

In other words, on 64-bit `nint` covers the full `long` range
(−2^63 to 2^63 − 1) and `nuint` covers the full `ulong` range
(0 to 2^64 − 1). The key numbers to remember: `int.MaxValue` is
2,147,483,647 (2^31 − 1) and `uint.MaxValue` is 4,294,967,295 (2^32 − 1) —
those are the limits a 32-bit build hits.

```csharp
Console.WriteLine($"nint size: {nint.Size} bytes");   // 8 on x64
Console.WriteLine($"nint max:  {nint.MaxValue}");     // 9223372036854775807 on x64
Console.WriteLine($"nuint max: {nuint.MaxValue}");    // 18446744073709551615 on x64
```

`nint.Size` is a compile-time constant per target, so `sizeof(nint)` is
also available in safe code — useful for buffer-size arithmetic that must
be right on both platforms.

## Arithmetic: They Behave Like Ordinary Integers

Unlike `IntPtr`, `nint` supports the full set of arithmetic and comparison
operators, and it converts implicitly from `int` and explicitly from
`long`:

```csharp
nint a = 10;
nint b = 3;
nint sum = a + b;        // 13
nint product = a * b;    // 30
nint remainder = a % b;  // 1
bool bigger = a > b;     // true

// Implicit from int, explicit from long (may truncate on 32-bit).
nint fromInt = 42;
nint fromLong = (nint)100L;

// Pointer arithmetic over unmanaged memory.
unsafe
{
    int* buffer = stackalloc int[10];
    nint index = 5;
    int value = buffer[index]; // same as *(buffer + index)
}
```

Overflow follows the same rules as other integer types: unchecked by
default (wraps silently), checked inside a `checked` block. On a 32-bit
build, assigning a `long` larger than 2,147,483,647 to a `nint` truncates
silently in unchecked code — the same trap as casting `long` to `int`.

## Interop: The Main Use Case

Native signatures that use `size_t`, `ssize_t`, `intptr_t`, or `uintptr_t`
map directly to `nuint` / `nint`, and the P/Invoke declaration stays
correct on both 32-bit and 64-bit:

```csharp
using System.Runtime.InteropServices;

// size_t strlen(const char* str) — returns size_t, so nuint.
[DllImport("libc.so.6", EntryPoint = "strlen")]
static extern nuint StrLen(byte* str);

// ssize_t read(int fd, void* buf, size_t count) — count is size_t.
[DllImport("libc.so.6", EntryPoint = "read")]
static extern nint Read(int fd, void* buf, nuint count);
```

Before `nint`, these were declared with `IntPtr` / `UIntPtr` and every
call site paid for a `.ToInt64()` or a cast. With `nint`, the call site is
plain integer arithmetic, and the declaration is right on both platforms
without `#if` blocks.

## nint in Generic Math

`nint` and `nuint` implement the generic-math interfaces (`IBinaryInteger<nint>`,
`ISignedNumber<nint>`, and so on), so they work in generic algorithms
constrained to `INumber<T>`:

```csharp
// Works for int, long, nint, nuint, BigInteger — any INumber<T>.
static T Sum<T>(ReadOnlySpan<T> values) where T : INumber<T>
{
    T total = T.Zero;
    foreach (T v in values) total += v;
    return total;
}

nint total = Sum(new nint[] { 1, 2, 3, 4, 5 }.AsSpan()); // 15
```

`IntPtr` does not implement these interfaces. If a generic algorithm needs
to run over pointer-sized integers, `nint` is the type to use.

## nint vs IntPtr vs long

| | `nint` | `IntPtr` | `long` |
|---|---|---|---|
| Size | Pointer-sized (4 or 8 bytes) | Pointer-sized (4 or 8 bytes) | Always 8 bytes |
| Arithmetic | Full operators | None (must convert) | Full operators |
| Generic math | Yes (`INumber<T>`) | No | Yes |
| Conversions | Implicit from `int` | Explicit only | Implicit from `int` |
| Best for | Native-sized integers, P/Invoke | Opaque handles, `void*` wrappers | Fixed 64-bit values |

The rule: use `long` when the value is *defined* as 64-bit (a database ID,
a timestamp, a file offset in a format spec). Use `nint` when the value is
*defined* as pointer-sized (a native API parameter, an array length passed
to native code, pointer arithmetic). Use `IntPtr` when the value is an
opaque handle you never do arithmetic on.

## Pitfalls

- **Platform-dependent range.** Code that works on 64-bit can overflow on
  32-bit: `nint.MaxValue` is 2,147,483,647 on x86. Do not use `nint` for
  values that must hold more than 2^31 − 1 on every platform.
- **Serialization.** `nint` serializes as 4 bytes on 32-bit and 8 bytes on
  64-bit. Never write a `nint` directly into a file format or a network
  protocol — use a fixed-width type (`int` / `long`) for anything
  persisted.
- **`nint` is not `IntPtr`.** They are different types; converting
  between them needs an explicit cast, and `void*` converts to `nint`
  only in `unsafe` code.

## Key Takeaways

- `nint` / `nuint` are pointer-sized integers: 4 bytes on 32-bit,
  8 bytes on 64-bit, with `nint.MaxValue` equal to `long.MaxValue`
  (9,223,372,036,854,775,807) on a 64-bit process.
- They support full arithmetic, comparison, and generic math
  (`INumber<T>`), unlike `IntPtr`.
- Their main use is interop: `size_t` maps to `nuint`, `ssize_t` to
  `nint`, and the declaration stays correct on both platforms.
- Use `long` for values defined as 64-bit, `nint` for values defined as
  pointer-sized, and `IntPtr` for opaque handles.
- Never persist a `nint` — its serialized size depends on the platform.
