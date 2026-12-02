# Function Pointers in C#

C# 9 introduced function pointers — `delegate*` — a way to hold the
address of a method directly, without creating a `delegate` object. A
delegate is a heap-allocated object that wraps a method (plus a target for
instance methods). A function pointer is just an address: 8 bytes on a
64-bit process, no allocation, no indirection through an object.

```csharp
unsafe
{
    // A pointer to a static method taking two ints and returning an int.
    delegate* managed<int, int, int> add = &Add;
    int result = add(3, 4); // 7 — called through the pointer
}

static int Add(int a, int b) => a + b;
```

The syntax reads like a generic type: `delegate* managed<...>` lists the
parameter types, with the return type last. The call looks like an ordinary
method call. The difference is entirely in what is allocated: nothing.

## managed vs unmanaged Calling Conventions

The calling convention is part of the type, and it decides how arguments
are passed in registers and who cleans up the stack:

```csharp
unsafe
{
    // Managed convention — calling a C# method.
    delegate* managed<int, int> square = &Square;

    // Cdecl — the C convention used by most native libraries on Linux.
    delegate* unmanaged[Cdecl]<int, int> nativeSquare = &NativeSquare;

    // Stdcall — the Windows API convention.
    delegate* unmanaged[Stdcall]<int, int> winSquare = &WinSquare;
}
```

The conventions that matter in practice:

| Convention | Used by | Notes |
|---|---|---|
| `managed` | C# methods | Default for `delegate*` without a qualifier |
| `Cdecl` | C libraries on Linux/macOS, most P/Invoke targets | Caller cleans the stack; supports varargs |
| `Stdcall` | Win32 APIs | Callee cleans the stack |
| `ThisCall` | C++ instance methods | `this` passed in a register |
| `Fastcall` | Some native code | First arguments in registers |

Getting the convention wrong does not produce a compile error — it
corrupts the stack at runtime. If a native function is declared `Cdecl`
and you call it as `Stdcall`, the stack pointer ends up wrong after the
call. Always match the convention the native side actually uses.

## Function Pointers vs Delegates

| | `delegate` | `delegate*` |
|---|---|---|
| Allocation | Heap object per delegate instance | None — 8 bytes, the address itself |
| Target | Can capture an instance (`this`) or a closure | Static methods only (or an explicit `this` via `unmanaged[ThisCall]`) |
| Multicast | Yes (`+=` chains multiple methods) | No — one address |
| Invocation | Virtual call through the object | Direct call through the address |
| Safety | Fully safe code | Requires `unsafe` context |
| Interop | Needs `Marshal.GetFunctionPointerForDelegate` | Can be passed to native code directly |

Delegates are the right default: they are safe, they capture state, they
compose with `+=`, and they work with events and LINQ. Function pointers
are for the narrow cases where a delegate's allocation or indirection is
measured to matter — a callback invoked millions of times per second, or a
native API that takes a raw function pointer.

## Passing a Function Pointer to Native Code

This is the case that justifies the feature. A native library that takes a
callback used to require allocating a delegate, pinning it so the GC could
not move it, and passing `Marshal.GetFunctionPointerForDelegate`. With
`delegate*`, a static method's address can be passed directly:

```csharp
using System.Runtime.InteropServices;

unsafe
{
    // qsort from the C library: sort an array with a comparator callback.
    int[] values = { 5, 2, 9, 1, 7 };
    fixed (int* p = values)
    {
        delegate* unmanaged[Cdecl]<void*, void*, int> cmp = &CompareInts;
        qsort(p, (nuint)values.Length, (nuint)sizeof(int), cmp);
    }
    // values is now sorted: 1, 2, 5, 7, 9
}

[DllImport("libc.so.6", EntryPoint = "qsort")]
static extern unsafe void qsort(
    void* baseArray, nuint count, nuint size,
    delegate* unmanaged[Cdecl]<void*, void*, int> compar);

static unsafe int CompareInts(void* a, void* b)
{
    int x = *(int*)a, y = *(int*)b;
    return x.CompareTo(y);
}
```

The comparator is a plain static method — no delegate object is created,
nothing needs pinning, and the address is stable for the lifetime of the
process. (On Windows the same call uses `msvcrt.dll` instead of
`libc.so.6`.)

## Function Pointers as Struct Fields

Because a function pointer is a value type, it can live inside a struct —
the pattern native code uses for vtables and callback tables, now
expressible in C# without marshalling:

```csharp
unsafe struct NativeCallbacks
{
    public delegate* unmanaged[Cdecl]<int, void> OnEvent;
    public delegate* unmanaged[Cdecl]<int, int, int> OnCompute;
}
```

A struct like this can be passed to native code by reference, and the
native side calls back through the stored addresses. With delegates this
required `MarshalAs(UnmanagedType.FunctionPtr)` on every field and a
pinned delegate per callback.

## Rules and Pitfalls

- **Static methods only.** A function pointer cannot capture an instance
  or a closure. If the callback needs state, pass it through an explicit
  context parameter (`void* userData`) — the same way C does it.
- **No multicast, no `+=`.** One pointer, one method. Combining
  callbacks means writing a dispatcher method yourself.
- **Requires `unsafe`.** Any method that declares or calls through a
  `delegate*` must be in an `unsafe` context, and the project must allow
  unsafe code (`<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`).
- **The convention is part of the type.** `delegate* managed<int, int>`
  and `delegate* unmanaged[Cdecl]<int, int>` are different types; you
  cannot assign one to the other, and the compiler will not warn you if
  you lie to native code about which one you are passing.
- **Do not store a pointer to a method that can be unloaded.** In
  collectible `AssemblyLoadContext` scenarios, a function pointer keeps no
  reference to its assembly alive. If the assembly is unloaded, calling
  through the pointer is undefined behaviour.

## Key Takeaways

- `delegate* managed<int, int, int>` holds a method's address directly —
  8 bytes on a 64-bit process, no heap allocation, no delegate object.
- The calling convention (`managed`, `Cdecl`, `Stdcall`, `ThisCall`,
  `Fastcall`) is part of the type; a mismatch with the native side
  corrupts the stack at runtime with no compile-time warning.
- Function pointers are static-only, single-target, and require `unsafe`;
  they cannot capture state or multicast like delegates.
- The main legitimate use is interop: passing a callback to native code
  without allocating and pinning a delegate.
- Delegates remain the default — use `delegate*` only when the allocation
  or the native signature is measured to matter.
