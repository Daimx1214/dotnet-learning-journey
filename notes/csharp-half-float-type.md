# The Half Floating-Point Type

`Half` is a 16-bit floating-point type, added in .NET 5. It follows the
IEEE 754 binary16 format: 1 sign bit, 5 exponent bits, 10 mantissa bits.
A `float` is 32 bits (8 exponent, 23 mantissa) and a `double` is 64 bits
(11 exponent, 52 mantissa). `Half` trades precision and range for half
the memory — which is exactly the trade machine-learning inference and
graphics want.

```csharp
Half h = (Half)1.5f;
Console.WriteLine(h);              // 1.5
Console.WriteLine(Half.MaxValue);  // 65504
Console.WriteLine(Half.MinValue);  // -65504
Console.WriteLine(Half.Epsilon);   // 5.9604645E-08 (smallest denormal)
```

## Precision and Range, With Real Numbers

The 10 mantissa bits give roughly 3 decimal digits of precision
(10 × log₁₀(2) ≈ 3.01 digits), against ~7 for `float` and ~16 for
`double`. The rounding is visible on ordinary values — these were
verified by packing the values as IEEE binary16:

| Value written | Stored as `Half` | Error |
|---|---|---|
| 1.1 | 1.099609375 | −0.000390625 |
| 0.1 | 0.0999755859375 | −0.0000244140625 |
| 3.3 | 3.30078125 | +0.00078125 |
| 1/3 | 0.333251953125 | −0.0000813802083 |

The gaps between representable values grow with magnitude. Near 1.0 the
spacing is 2⁻¹⁰ = 0.0009765625, so 1.0009765625 is representable but
1.0005 is not — it rounds to 1.0. Near 1,024 the spacing is 1.0, so
1,024.5 cannot be represented at all. And ten copies of `Half(0.1)` sum
to 0.999755859375, not 1.0 — an accumulated error of about −0.00024 from
rounding a single constant.

The range limits are equally concrete:

- **MaxValue: 65,504** — the largest finite `Half`. Converting 100,000 to
  `Half` overflows to `+Infinity`; it does not throw.
- **Min normal value: 2⁻¹⁴ ≈ 0.00006103515625** — below this, values are
  denormal and lose precision bit by bit.
- **Epsilon: ≈ 5.96 × 10⁻⁸** — the smallest positive denormal, 2⁻²⁴.

```csharp
Half big = (Half)100_000f;
Console.WriteLine(big);            // Infinity — silent overflow
Console.WriteLine(Half.IsInfinity(big)); // True

Half tiny = (Half)0.00001f;
Console.WriteLine(tiny);           // 9.765625E-06 (denormal, rounded)
```

## Half vs float vs double

| | `Half` | `float` | `double` |
|---|---|---|---|
| Bits | 16 | 32 | 64 |
| Mantissa bits | 10 | 23 | 52 |
| Decimal digits | ~3 | ~7 | ~16 |
| Max value | 65,504 | ~3.4 × 10³⁸ | ~1.8 × 10³⁰⁸ |
| Min normal | 6.1 × 10⁻⁵ | 1.18 × 10⁻³⁸ | 2.2 × 10⁻³⁰⁸ |
| Bytes per 1M values | 2 MB | 4 MB | 8 MB |

One million values as `Half` take 2 MB; as `float` 4 MB; as `double`
8 MB. That factor of two (or four) is the whole point: a neural network
with a hundred million weights halves its memory footprint and doubles
the number of weights that fit in a cache line.

## Where Half Belongs

**Machine learning.** Model weights and activations are usually stored
as `Half` (or `BFloat16`) during inference. The network was trained with
far more noise than the rounding error of a 16-bit float, so the lost
precision does not change predictions — but the halved memory doubles
throughput. `Tensor<T>` and ONNX Runtime both accept `Half` tensors.

**Graphics.** GPU vertex data, normals, and HDR colour values are often
16-bit floats. A normal vector component in [−1, 1] needs nowhere near
`float` precision, and halving the vertex buffer doubles the vertices
the GPU can stream.

**Storage and transport.** Sensor readings, audio samples, or telemetry
that only needs ~3 digits of precision can be stored as `Half` and
converted to `float` on read, halving disk and bandwidth.

## Where Half Does Not Belong

- **Money.** `decimal` exists for exact base-10 arithmetic; `Half`
  cannot represent 0.1 exactly (it stores 0.0999755859375).
- **Accumulation.** Summing thousands of `Half` values accumulates
  rounding error fast. Accumulate in `float` or `double` and convert the
  result back — the standard pattern in ML kernels.
- **Anything that can exceed 65,504.** Counters, timestamps, large
  measurements — `Half` overflows to `Infinity` silently.
- **General-purpose arithmetic.** If the values are not known to be small
  and precision-tolerant, `float` is the minimum sane choice.

```csharp
// Correct pattern: compute in float, store in Half.
float[] weights = LoadWeightsAsFloat();
Half[] stored = new Half[weights.Length];
for (int i = 0; i < weights.Length; i++)
    stored[i] = (Half)weights[i]; // range-check first in real code

// Accumulate in float, not Half.
float sum = 0;
foreach (Half w in stored) sum += (float)w;
```

## Arithmetic and Conversions

`Half` supports the usual operators, but arithmetic is done at `Half`
precision — there is no implicit promotion to `float`:

```csharp
Half a = (Half)1.5f;
Half b = (Half)2.25f;
Half c = a + b;          // 3.75 — exact here, both values are representable
Half d = a * (Half)0.1f; // 0.15 stored as 0.149993896484375, rounded

float f = (float)a;      // widening, always exact
double dd = (double)a;   // widening, always exact
Half back = (Half)f;     // narrowing, may round or overflow to Infinity
```

Conversions from `float`/`double` to `Half` are explicit (a cast is
required) because they can lose information. Conversions from `Half` to
`float`/`double` are implicit because they are exact. `Half` also parses
and formats like other numeric types: `Half.Parse("1.5")` and
`h.ToString("F2")` both work, and `Half` implements the generic-math
interfaces (`INumber<Half>`, `IFloatingPoint<Half>`).

## Key Takeaways

- `Half` is IEEE binary16: 1 sign bit, 5 exponent bits, 10 mantissa
  bits — about 3 decimal digits of precision and a max value of 65,504.
- Verified rounding: 1.1 stores as 1.099609375, 0.1 as 0.0999755859375,
  and ten copies of `Half(0.1)` sum to 0.999755859375, not 1.0.
- Converting a value above 65,504 (for example 100,000) to `Half` yields
  `Infinity` silently — it does not throw.
- `Half` halves memory versus `float` (2 MB vs 4 MB per million values),
  which is why ML inference and graphics use it for weights, activations,
  and vertex data.
- Accumulate in `float`/`double` and convert back; never use `Half` for
  money, counters, or anything that can exceed 65,504.
