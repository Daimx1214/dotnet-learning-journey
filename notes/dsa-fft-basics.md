# FFT Basics: The Fast Fourier Transform

Multiplying two polynomials of degree `n` the naive way takes
O(n²) — every coefficient of one times every coefficient of the
other. The Fast Fourier Transform (FFT) does it in **O(n log n)**
by changing representation: evaluate both polynomials at the
`n`-th roots of unity, multiply the values point by point (O(n)),
and interpolate back. The FFT is the fast evaluation/interpolation
step in both directions.

## Roots of Unity

The `n`-th roots of unity are the complex numbers `ω^k` where
`ω = e^(2πi/n)`. Evaluating a polynomial at all `n` of them
naively is O(n²), but the roots have a recursive structure: the
squares of the `n`-th roots are the `n/2`-th roots. So split the
polynomial into even and odd terms,

```
P(x) = P_even(x²) + x · P_odd(x²)
```

evaluate each half at the `n/2` roots recursively, and combine.
That is the Cooley-Tukey FFT, and its recurrence
`T(n) = 2T(n/2) + O(n)` solves to O(n log n).

```csharp
// Iterative Cooley-Tukey FFT on an array of Complex values.
// If invert is true, computes the inverse FFT (and divides by n).
static void Fft(Complex[] a, bool invert)
{
    int n = a.Length;

    // Bit-reversal permutation: reorder so the butterfly stages line up.
    for (int i = 1, j = 0; i < n; i++)
    {
        int bit = n >> 1;
        for (; (j & bit) != 0; bit >>= 1) j ^= bit;
        j ^= bit;
        if (i < j) (a[i], a[j]) = (a[j], a[i]);
    }

    for (int len = 2; len <= n; len <<= 1)
    {
        double ang = 2 * Math.PI / len * (invert ? -1 : 1);
        Complex wlen = new(Math.Cos(ang), Math.Sin(ang));
        for (int i = 0; i < n; i += len)
        {
            Complex w = Complex.One;
            for (int j = 0; j < len / 2; j++)
            {
                Complex u = a[i + j];
                Complex v = a[i + j + len / 2] * w;
                a[i + j] = u + v;
                a[i + j + len / 2] = u - v;
                w *= wlen;
            }
        }
    }

    if (invert)
        for (int i = 0; i < n; i++) a[i] /= n;
}

// Polynomial multiplication via FFT: returns the convolution.
static long[] Multiply(long[] a, long[] b)
{
    int n = 1;
    while (n < a.Length + b.Length - 1) n <<= 1; // next power of two
    var fa = new Complex[n];
    var fb = new Complex[n];
    for (int i = 0; i < a.Length; i++) fa[i] = a[i];
    for (int i = 0; i < b.Length; i++) fb[i] = b[i];

    Fft(fa, invert: false);
    Fft(fb, invert: false);
    for (int i = 0; i < n; i++) fa[i] *= fb[i];
    Fft(fa, invert: true);

    var result = new long[a.Length + b.Length - 1];
    for (int i = 0; i < result.Length; i++)
        result[i] = (long)Math.Round(fa[i].Real); // round: inverse FFT is exact up to float error
    return result;
}
```

## Worked Example: Convolution of [1, 2, 3] and [4, 5]

The convolution `c[k] = Σ a[i] · b[k - i]`:

- `c[0] = 1 · 4 = 4`
- `c[1] = 1 · 5 + 2 · 4 = 5 + 8 = 13`
- `c[2] = 2 · 5 + 3 · 4 = 10 + 12 = 22`
- `c[3] = 3 · 5 = 15`

Result: **[4, 13, 22, 15]**. This is exactly the coefficient list
of `(1 + 2x + 3x²)(4 + 5x) = 4 + 13x + 22x² + 15x³` — check by
expanding by hand. The FFT computes the same four numbers in
O(n log n) instead of O(n²).

## When to Use FFT vs Naive Multiplication

- **Naive O(n²)** wins for small inputs (a few hundred
  coefficients): no complex arithmetic, no padding, no rounding.
- **FFT O(n log n)** wins for large inputs: multiplying
  thousand-digit numbers, big polynomial products, or signal
  processing (convolution is filtering).
- **Number Theoretic Transform (NTT):** the same algorithm over
  a finite field instead of complex numbers — exact integer
  results, no rounding, at the cost of a suitable prime modulus.

## The Inverse FFT and Rounding

The inverse FFT is the same algorithm with the sign of the angle
flipped and a final division by `n`. Because the inputs are
integers, the true result is an integer, but floating-point error
leaves values like `12.999999998` — so round to the nearest
integer. If coefficients are large (above ~10^9), the rounding
can fail; split each number into 15-bit chunks, or use an NTT.

## Key Takeaways

- FFT evaluates a polynomial at the roots of unity in O(n log n)
  by splitting into even/odd halves recursively.
- Convolution becomes point-wise multiplication in the value
  domain: FFT both inputs, multiply, inverse FFT.
- Verified by hand: `[1, 2, 3] * [4, 5] = [4, 13, 22, 15]`
  (e.g. `c[1] = 1·5 + 2·4 = 13`).
- The inverse FFT flips the angle sign and divides by `n`; round
  the result because floating-point error leaves near-integers.
- Use naive O(n²) multiplication for small inputs; FFT pays off
  for large ones, and NTT gives exact results when rounding is a
  risk.
