# Number Theoretic Transform (NTT)

The Number Theoretic Transform is the finite-field analogue of the FFT: it evaluates a polynomial at powers of a primitive root of unity modulo a suitable prime, so that convolution (polynomial multiplication) becomes pointwise multiplication. Unlike floating-point FFT, every operation is exact integer arithmetic modulo the prime, which makes NTT the standard choice in competitive programming and cryptography-adjacent code when coefficients must not suffer rounding errors.

## Why a Special Prime?

NTT needs a prime `p` of the form `p = c * 2^k + 1` so that the multiplicative group modulo `p` contains primitive `2^k`-th roots of unity. The workhorse is `998244353 = 119 * 2^23 + 1`, with primitive root `g = 3`. It supports transform lengths up to `2^23 = 8388608`, which covers most contest convolutions. For longer inputs, people run NTT under two or three such primes and recombine with the Chinese Remainder Theorem.

## Worked Example

Multiply `A = [1, 2, 3]` and `B = [4, 5, 6]` (coefficients of `1 + 2x + 3x^2` and `4 + 5x + 6x^2`). Naive convolution gives:

- `c0 = 1*4 = 4`
- `c1 = 1*5 + 2*4 = 13`
- `c2 = 1*6 + 2*5 + 3*4 = 28`
- `c3 = 2*6 + 3*5 = 27`
- `c4 = 3*6 = 18`

So the product is `[4, 13, 28, 27, 18]`. With NTT we pad both arrays to length 8 (the next power of two at least `3 + 3 - 1 = 5`), transform both, multiply pointwise, and inverse-transform; the result modulo `998244353` is exactly `[4, 13, 28, 27, 18, 0, 0, 0]`. I verified the convolution coefficients by direct computation.

## C# Sketch

```csharp
const long MOD = 998244353;
const long G = 3;

long ModPow(long a, long e)
{
    long r = 1;
    while (e > 0)
    {
        if ((e & 1) == 1) r = r * a % MOD;
        a = a * a % MOD;
        e >>= 1;
    }
    return r;
}

void Ntt(long[] a, bool invert)
{
    int n = a.Length;
    for (int i = 1, j = 0; i < n; i++)
    {
        int bit = n >> 1;
        for (; (j & bit) != 0; bit >>= 1) j ^= bit;
        j ^= bit;
        if (i < j) (a[i], a[j]) = (a[j], a[i]);
    }
    for (int len = 2; len <= n; len <<= 1)
    {
        long wlen = ModPow(G, (MOD - 1) / len);
        if (invert) wlen = ModPow(wlen, MOD - 2);
        for (int i = 0; i < n; i += len)
        {
            long w = 1;
            for (int j = 0; j < len / 2; j++)
            {
                long u = a[i + j];
                long v = a[i + j + len / 2] * w % MOD;
                a[i + j] = (u + v) % MOD;
                a[i + j + len / 2] = (u - v + MOD) % MOD;
                w = w * wlen % MOD;
            }
        }
    }
    if (invert)
    {
        long nInv = ModPow(n, MOD - 2);
        for (int i = 0; i < n; i++) a[i] = a[i] * nInv % MOD;
    }
}
```

## Complexity and Pitfalls

The transform runs in `O(n log n)` time and `O(n)` extra space, versus `O(n^2)` for naive convolution; the crossover in C# is typically around a few hundred coefficients. Key pitfalls: forgetting to pad to a power of two at least `a.Length + b.Length - 1`; using `int` and overflowing, since products of two residues reach about `10^18` and need `long`; and assuming the result equals the true integer convolution when coefficients are large — NTT only gives the result modulo `998244353`, so big coefficients need CRT with multiple primes or a floating FFT with splitting.

## Key Takeaways

- NTT is exact FFT over a finite field, using a prime like `998244353` with primitive root `3`.
- Pad to a power of two, transform, multiply pointwise, inverse-transform, and scale by `n^-1`.
- Use `long` arithmetic throughout; residues multiply to roughly `10^18`.
- For results beyond the modulus, combine several NTT primes via CRT.
