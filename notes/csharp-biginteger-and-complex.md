# BigInteger and Complex

Most numeric code lives happily inside `int`, `long`, and `double`. Two
types in `System.Numerics` cover the cases those cannot: `BigInteger` for
integers of arbitrary size, and `Complex` for arithmetic with an imaginary
part. Both are value types, both are immutable, and both are slower than
the primitives — reach for them only when the problem genuinely needs them.

## BigInteger: Integers Without a Ceiling

`BigInteger` grows as needed. `long` tops out at about 9.2 × 10¹⁸; a
`BigInteger` has no fixed limit beyond available memory.

```csharp
using System.Numerics;

BigInteger a = BigInteger.Parse("1267650600228229401496703205376"); // 2^100
BigInteger b = BigInteger.Pow(2, 100);
Console.WriteLine(a == b); // True

BigInteger factorial = BigInteger.One;
for (int i = 2; i <= 100; i++) factorial *= i;
Console.WriteLine(factorial.ToString().Length); // 158 — 100! has 158 digits
```

It supports the operators you expect — `+`, `-`, `*`, `/`, `%`, `<<`, `>>`,
comparisons — plus static helpers such as `BigInteger.GreatestCommonDivisor`,
`BigInteger.ModPow` (modular exponentiation, the workhorse of RSA-style
crypto), and `BigInteger.Log`.

```csharp
// Modular exponentiation: 7^123 mod 100 — fast even for huge exponents
BigInteger r = BigInteger.ModPow(7, 123, 100);
Console.WriteLine(r); // 43

// GCD the easy way
Console.WriteLine(BigInteger.GreatestCommonDivisor(48, 180)); // 12
```

`ModPow(7, 123, 100)` = 43 can be checked by hand: 7² = 49, 7⁴ = 49² =
2401 ≡ 1 (mod 100), so 7^120 ≡ 1^30 = 1 and 7^123 = 7^120 · 7³ ≡ 343 ≡ 43.
The shortcut works because 7⁴ ≡ 1 (mod 100); `ModPow` does the same kind
of squaring internally, which is why it stays fast for 2048-bit exponents.

## When BigInteger Is (and Isn't) the Answer

Good fits:

- **Combinatorics and factorials** — 20! already overflows `long`
  (20! = 2,432,902,008,176,640,000, while `long.MaxValue` is
  9,223,372,036,854,775,807 — 20! fits, 21! does not).
- **Cryptography** — RSA keys are 2048-bit integers; `ModPow` exists for
  exactly this.
- **Exact decimal-free arithmetic** on numbers bigger than 64 bits, e.g.
  converting between huge bases or checksums.

Bad fits:

- **Money** — use `decimal`, which is exact in base 10 and has fixed
  precision; `BigInteger` has no fractional part at all.
- **Hot loops** — `BigInteger` allocates on the heap for large values and
  every operation is a multi-word loop. A `long` is orders of magnitude
  faster. Profile before replacing a primitive.
- **Floating-point math** — there is no `BigInteger` square root for
  non-integers; use `double` or `decimal` instead.

Parsing and formatting work like the primitives: `BigInteger.Parse`,
`TryParse`, and `ToString("N0")` for grouped digits. One trap:
`new BigInteger(byte[])` interprets the array as **little-endian two's
complement**, so a byte array starting with a high bit set becomes a
negative number unless you append a `0x00` byte.

## Complex: Arithmetic With an Imaginary Part

`Complex` represents `a + bi`, where `i² = -1`. It stores `Real` and
`Imaginary` as doubles and overloads the usual operators.

```csharp
using System.Numerics;

Complex z1 = new Complex(3, 4);   // 3 + 4i
Complex z2 = new Complex(1, 2);   // 1 + 2i

Console.WriteLine(z1 + z2);       // (4, 6)   — 4 + 6i
Console.WriteLine(z1 * z2);       // (-5, 10) — see the worked example below
Console.WriteLine(z1.Magnitude);  // 5
Console.WriteLine(z1.Phase);      // 0.927... radians (atan2(4, 3))
Console.WriteLine(Complex.Conjugate(z1)); // (3, -4)
```

`Complex.FromPolarCoordinates(magnitude, phase)` builds a number from its
polar form, and `Complex.Pow`, `Complex.Sqrt`, `Complex.Exp`, `Complex.Log`,
and the trigonometric functions are all available as static methods.

## Worked Example: Multiplying (3 + 4i) by (1 + 2i)

Multiply term by term, remembering `i² = -1`:

```
(3 + 4i)(1 + 2i) = 3·1 + 3·2i + 4i·1 + 4i·2i
                 = 3 + 6i + 4i + 8i²
                 = 3 + 10i − 8
                 = −5 + 10i
```

So `z1 * z2 = (-5, 10)`, matching the code above. The magnitude checks out
too: |3 + 4i| = √(3² + 4²) = √25 = 5, and |1 + 2i| = √5. Magnitudes
multiply: |z1 · z2| = 5√5 = √125, and |−5 + 10i| = √(25 + 100) = √125. ✓

A second check, squaring: (3 + 4i)² = 9 + 24i + 16i² = −7 + 24i, and
|−7 + 24i| = √(49 + 576) = √625 = 25 = 5², exactly the square of |z1|. ✓

## Where Complex Numbers Actually Show Up

- **Signal processing and FFTs** — the discrete Fourier transform is
  defined over complex numbers; `System.Numerics` has no built-in FFT,
  but every FFT implementation you write or consume is built on `Complex`.
- **Electrical engineering** — impedance, phasors, AC circuit analysis.
- **2D geometry and rotations** — multiplying by a unit complex number
  rotates a point: `(x + yi) · (cos θ + i sin θ)` rotates `(x, y)` by θ.
  This is often cleaner than a rotation matrix.
- **Fractals** — the Mandelbrot iteration `z = z² + c` is a few lines with
  `Complex`, and `Magnitude > 2` is the escape test.

## Key Takeaways

- `BigInteger` has no size ceiling: 100! is a 158-digit number it handles
  exactly, and `ModPow` makes huge modular exponentiation cheap.
- 20! fits in a `long` (2,432,902,008,176,640,000) but 21! does not —
  that boundary is the usual reason to switch to `BigInteger`.
- `BigInteger` is exact but heap-allocated and slow; never use it for
  money (`decimal`) or hot-loop arithmetic (`long`/`double`).
- `Complex` gives `a + bi` arithmetic with `Magnitude`, `Phase`,
  `Conjugate`, and `FromPolarCoordinates`; (3 + 4i)(1 + 2i) = −5 + 10i.
- Multiplying by a unit complex number rotates a 2D point — a neat
  alternative to rotation matrices.
- Watch the `byte[]` constructor: it reads little-endian two's
  complement, so a leading high bit flips the sign unless you pad a
  `0x00` byte.
