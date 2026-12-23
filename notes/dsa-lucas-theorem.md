# Lucas' Theorem (Binomial Coefficients Modulo a Prime)

Lucas' theorem computes `binom(n, k) mod p` for a prime `p` even when `n` is astronomically large, by breaking `n` and `k` into base-`p` digits. If `n` has digits `n_i` and `k` has digits `k_i` in base `p`, then `binom(n, k) = product over i of binom(n_i, k_i) (mod p)`, where `binom(n_i, k_i)` is treated as `0` whenever `k_i > n_i`. It is the standard tool for huge-`n`, small-prime binomial problems.

## Why It Works

Modulo a prime `p`, the polynomial identity `(1 + x)^p = 1 + x^p` holds because `p` divides every intermediate binomial coefficient `binom(p, i)`. Writing `n` in base `p` and expanding `(1 + x)^n` as a product of such blocks shows that the coefficient of `x^k` factorizes digit by digit — exactly the theorem. An immediate corollary: `binom(n, k)` is odd iff every 1-bit of `k` is also a 1-bit of `n`, i.e. `(k & n) == k` (the `p = 2` case).

## Worked Example

Compute `binom(14, 6) mod 5`. In base 5, `14 = 24_5` (that is, `2*5 + 4`) and `6 = 11_5` (`1*5 + 1`). Lucas gives `binom(2, 1) * binom(4, 1) = 2 * 4 = 8 = 3 (mod 5)`. Direct check: `binom(14, 6) = 3003`, and `3003 mod 5 = 3`. Agreement confirmed by direct computation.

A zero case: `binom(10, 3) mod 5`. Base 5: `10 = 20_5`, `3 = 03_5`. The low digit gives `binom(0, 3) = 0`, so the whole product is `0`. Indeed `binom(10, 3) = 120`, divisible by 5. This digit test instantly tells you whether `p` divides a binomial coefficient, without computing it.

## C# Sketch

```csharp
// binom(n, k) mod prime p, for huge n, k and small p.
// Precompute factorials mod p once; each digit binomial is O(1).
class Lucas
{
    private readonly int p;
    private readonly long[] fact, invFact;

    public Lucas(int p)
    {
        this.p = p;
        fact = new long[p];
        invFact = new long[p];
        fact[0] = 1;
        for (int i = 1; i < p; i++) fact[i] = fact[i - 1] * i % p;
        invFact[p - 1] = ModPow(fact[p - 1], p - 2, p);
        for (int i = p - 2; i >= 0; i--) invFact[i] = invFact[i + 1] * (i + 1) % p;
    }

    private long SmallBinom(int n, int k)
    {
        if (k < 0 || k > n) return 0;
        return fact[n] * invFact[k] % p * invFact[n - k] % p;
    }

    public long Binom(long n, long k)
    {
        if (k < 0 || k > n) return 0;
        long result = 1;
        while (n > 0 || k > 0)
        {
            result = result * SmallBinom((int)(n % p), (int)(k % p)) % p;
            if (result == 0) return 0;
            n /= p;
            k /= p;
        }
        return result;
    }

    private static long ModPow(long a, long e, long mod)
    {
        long r = 1;
        while (e > 0)
        {
            if ((e & 1) == 1) r = r * a % mod;
            a = a * a % mod;
            e >>= 1;
        }
        return r;
    }
}
```

## Complexity and Pitfalls

Precomputation is `O(p)` time and space, and each query costs `O(log_p n)` digit binomials. That makes Lucas ideal when `p` is small (say up to `10^6` or `10^7`) and `n` huge; for large `p` with moderate `n`, plain factorials modulo `p` are better, and for prime powers `p^q` you need the Ex Lucas algorithm. Pitfalls: Lucas requires `p` prime — applying it to composite moduli gives wrong answers; the digit binomial must return `0` when `k_i > n_i` rather than erroring; and factorials must be taken modulo `p`, where `fact[p]` would be `0`, so the precomputation stops at `p - 1`.

## Key Takeaways

- Write `n` and `k` in base `p`; `binom(n, k) mod p` is the product of digit-wise binomials.
- Any digit with `k_i > n_i` makes the result `0`, i.e. `p` divides the coefficient.
- For `p = 2`, `binom(n, k)` is odd iff `(k & n) == k`.
- Cost is `O(p)` preprocessing plus `O(log_p n)` per query; `p` must be prime.
