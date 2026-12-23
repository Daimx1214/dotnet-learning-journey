# Möbius Function and Inversion

The Möbius function `μ(n)` is defined by the prime factorization of `n`: `μ(1) = 1`; `μ(n) = 0` if any prime squared divides `n`; otherwise `μ(n) = (-1)^k` where `k` is the number of distinct prime factors. It is the arithmetic engine behind inclusion-exclusion over primes, and Möbius inversion lets you recover a function from its divisor sums.

## Key Identities

The fundamental identity is `sum_{d | n} μ(d) = 1` if `n = 1`, and `0` otherwise. From it, inversion follows: if `g(n) = sum_{d | n} f(d)`, then `f(n) = sum_{d | n} μ(d) * g(n/d)`. A classic application counts coprime pairs or numbers coprime to `n`: the count of integers in `[1, N]` coprime to `n` is `sum_{d | n} μ(d) * floor(N / d)`. Another counts squarefree numbers up to `N`: `sum_{i=1}^{sqrt(N)} μ(i) * floor(N / i^2)`.

## Worked Example

Values for `n = 1..12` are `1, -1, -1, 0, -1, 1, -1, 0, 0, 1, -1, 0` (verified by factorization: `6 = 2*3` has two primes so `μ(6) = 1`; `4 = 2^2` and `12 = 2^2*3` give `0`). Check the divisor identity at `n = 30 = 2*3*5`: divisors with nonzero `μ` are `1, 2, 3, 5, 6, 10, 15, 30` with values `1, -1, -1, -1, 1, 1, 1, -1`, summing to `0`, as promised. Now count squarefree numbers up to `30`: `sum μ(i) * floor(30 / i^2)` for `i = 1..5` gives `30 - 7 - 3 - 0 - 1 = 19`. Indeed the non-squarefree numbers up to 30 are those divisible by `4, 9, or 25`: `4, 8, 9, 12, 16, 18, 20, 24, 25, 27, 28` — eleven numbers, and `30 - 11 = 19`. Both computations agree; I verified them directly.

## C# Sketch

```csharp
// Linear sieve computing mu[0..n] in O(n).
int[] MobiusSieve(int n)
{
    var mu = new int[n + 1];
    var primes = new List<int>();
    var isComposite = new bool[n + 1];
    mu[1] = 1;
    for (int i = 2; i <= n; i++)
    {
        if (!isComposite[i]) { primes.Add(i); mu[i] = -1; }
        foreach (int p in primes)
        {
            long v = (long)i * p;
            if (v > n) break;
            isComposite[v] = true;
            if (i % p == 0) { mu[v] = 0; break; } // p^2 divides v
            mu[v] = -mu[i];
        }
    }
    return mu;
}

// Count squarefree numbers <= N using mu up to sqrt(N).
long CountSquarefree(long n, int[] mu)
{
    long total = 0;
    for (long i = 1; i * i <= n; i++)
        total += mu[i] * (n / (i * i));
    return total;
}
```

## Complexity and Pitfalls

The linear sieve computes `μ` up to `n` in `O(n)` time and space; the squarefree count then needs only `O(sqrt(N))` terms, so `N` up to `10^12` is easy with a sieve to `10^6`. Pitfalls: `μ` values are in `{-1, 0, 1}`, so sums can be negative intermediate — use signed types; in the linear sieve, the `break` after `i % p == 0` is essential for both correctness of the "smallest prime" invariant and linear time; and when applying inversion, be careful about which argument of `g` gets `μ(d)` versus `μ(n/d)` — both forms exist and mixing them silently breaks results.

## Why the Divisor Sum Vanishes

For `n > 1` with `k` distinct prime factors, only squarefree divisors contribute to `sum_{d|n} μ(d)`, and those correspond to subsets of the `k` primes. A subset of size `j` contributes `(-1)^j`, and there are `binom(k, j)` such subsets, so the sum is `(1 - 1)^k = 0`. This is precisely inclusion-exclusion in disguise, which is why `μ` appears whenever a counting problem excludes multiples of a set of primes: the alternating signs over subsets are packaged into a single multiplicative function that a sieve can precompute once and reuse for many queries.

## Key Takeaways

- `μ(n)` is `0` for non-squarefree `n`, else `(-1)^(number of distinct prime factors)`.
- `sum_{d|n} μ(d)` is the indicator of `n = 1`, which powers Möbius inversion.
- Coprime and squarefree counting reduce to short alternating sums involving `μ`.
- A linear sieve computes `μ` for all values up to `n` in `O(n)`.
