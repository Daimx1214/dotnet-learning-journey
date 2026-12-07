# SIMD and Hardware Intrinsics in C#

A modern CPU can process several numbers with a single instruction
— **SIMD** (Single Instruction, Multiple Data). A 256-bit AVX
register holds eight `float`s at once, so one add instruction adds
eight pairs. .NET exposes this through `System.Numerics.Vector<T>`
(portable, picks the widest instruction set at runtime) and through
`System.Runtime.Intrinsics` (`Vector128<T>` / `Vector256<T>`,
explicit control, hardware-specific).

## The Basic Idea

Scalar code loops element by element:

```csharp
for (int i = 0; i < a.Length; i++) result[i] = a[i] + b[i];
```

Vector code loads a whole register's worth at once:

```csharp
int vectorSize = Vector<float>.Count; // 8 on AVX2, 4 on SSE2
for (int i = 0; i <= a.Length - vectorSize; i += vectorSize)
{
    var va = new Vector<float>(a, i);
    var vb = new Vector<float>(b, i);
    (va + vb).CopyTo(result, i);
}
// Handle the tail (a.Length % vectorSize elements) with a scalar loop.
```

`Vector<float>.Count` is 8 on a machine with AVX2 and 4 on SSE2-only
hardware — the same code adapts, which is the point of the portable
`Vector<T>` API.

## Worked Example: Dot Product

```csharp
using System.Numerics;

float[] a = { 1, 2, 3, 4, 5, 6, 7, 8 };
float[] b = { 8, 7, 6, 5, 4, 3, 2, 1 };

var va = new Vector<float>(a); // one 256-bit load: all 8 values
var vb = new Vector<float>(b);
var products = va * vb;        // one multiply: 8 lanes at once
float dot = Vector.Sum(products);

Console.WriteLine(dot); // 120
```

Hand-check the scalar result: 1·8 + 2·7 + 3·6 + 4·5 + 5·4 + 6·3 +
7·2 + 8·1 = 8 + 14 + 18 + 20 + 20 + 18 + 14 + 8 = **120**. The
vector version computes exactly the same eight products, just in
one instruction instead of eight. (A related check: the plain sum
1 + 2 + ... + 8 = 36, which is what `Vector.Sum(new Vector<int>(...))`
would return for an int vector of 1..8.)

When the array length is not a multiple of the vector width, the
remaining tail elements are handled by a scalar loop — the pattern
in the first snippet. Forgetting the tail is the classic SIMD bug.

## Vector128 / Vector256: Explicit Intrinsics

For full control, `System.Runtime.Intrinsics` exposes the hardware
directly:

```csharp
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

if (Avx2.IsSupported)
{
    var va = Vector256.LoadUnsafe(ref a[0]);
    var vb = Vector256.LoadUnsafe(ref b[0]);
    var sum = Avx2.Add(va, vb); // exactly one AVX2 add instruction
}
```

`Vector128<T>` maps to SSE (4 floats / 2 doubles), `Vector256<T>`
to AVX (8 floats / 4 doubles), and `Vector512<T>` to AVX-512 (16
floats). Always guard with `Avx2.IsSupported` / `Sse2.IsSupported`
— running an AVX2 instruction on a CPU without it crashes. The
`System.Numerics.Vector<T>` API does this dispatch for you, which
is why it is the default choice.

## When SIMD Helps — and When It Does Not

**Helps:**

- Tight numeric loops over large arrays: dot products, sums,
  element-wise arithmetic, image pixel processing, physics.
- Data-parallel work with no branches and no dependencies between
  elements.
- Throughput-bound code where the CPU, not memory, is the limit.

**Does not help:**

- **Small arrays:** loading a vector and handling the tail costs
  more than the scalar loop saves. Below roughly a few dozen
  elements, scalar code usually wins.
- **Branchy code:** a lane that needs a different branch than its
  neighbours forces masking or a scalar fallback, wiping out the
  gain.
- **Memory-bound code:** if the bottleneck is fetching data from
  RAM, wider instructions just wait for memory faster. Measure
  first.
- **Dependent chains:** if element `i+1` depends on element `i`
  (a running scan, a recurrence), lanes cannot run in parallel.

## Key Takeaways

- SIMD processes a whole register of numbers per instruction:
  `Vector<float>` holds 8 floats on AVX2, 4 on SSE2.
- Dot product of [1..8] and [8..1] = 8 + 14 + 18 + 20 + 20 + 18 +
  14 + 8 = **120**, computed in one vector multiply.
- Always handle the tail when the length is not a multiple of the
  vector width, and guard hardware intrinsics with
  `Avx2.IsSupported` / `Sse2.IsSupported`.
- SIMD wins on large, branch-free, CPU-bound numeric loops; it
  loses on small arrays, branchy code, and memory-bound work.
- Prefer `System.Numerics.Vector<T>` for portability; reach for
  `Vector128`/`Vector256` only when you need exact instruction
  control.
