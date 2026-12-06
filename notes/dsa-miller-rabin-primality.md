# Miller-Rabin Primality Testing

Trial division checks every prime up to `sqrt(n)`, which is far too
slow for the 32- and 64-bit integers that show up in hashing,
cryptography and number-theory problems. Miller-Rabin is a
**probabilistic** test: it is fast (O(k log³ n) for k rounds) and,
with the right bases, it is *deterministic* for every integer in a
known range.

## Fermat's Little Theorem, and Why It Is Not Enough

Fermat's little theorem says that for a prime `p` and any `a` not
divisible by `p`, `a^(p-1) ≡ 1 (mod p)`. So if `a^(n-1) ≢ 1 (mod n)`,
`n` is definitely composite. The problem is the converse: some
composite numbers, the **Carmichael numbers** (561 = 3 × 11 × 17 is
the smallest), pass the Fermat test for *every* base `a` coprime to
`n`. A Fermat test alone can never catch them.

## The Miller-Rabin Witness Test

Write `n - 1 = 2^s · d` with `d` odd. For a prime `n`, the sequence

```
a^d, a^(2d), a^(4d), ..., a^(2^(s-1) d)  (mod n)
```

must hit `1` at the first step, or hit `n - 1` at some step — because
the only square roots of 1 modulo a prime are `±1`. If the sequence
hits `1` without the previous value being `n - 1`, `a` is a
**witness** that `n` is composite. A composite `n` has witnesses for
at least 3/4 of all bases, so each random round cuts the error
probability to at most 1/4.

```csharp
// Deterministic for n < 2^32 with bases { 2, 7, 61 }.
static bool IsPrime(ulong n)
{
    if (n < 2) return false;

    // Small primes: cheap trial division first.
    foreach (ulong p in new ulong[] { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37 })
    {
        if (n % p == 0) return n == p;
    }

    // Factor n - 1 into 2^s * d with d odd.
    ulong d = n - 1;
    int s = 0;
    while ((d & 1) == 0) { d >>= 1; s++; }

    foreach (ulong a in new ulong[] { 2, 7, 61 })
    {
        if (a % n == 0) continue;
        ulong x = ModPow(a, d, n);
        if (x == 1 || x == n - 1) continue;

        bool composite = true;
        for (int r = 1; r < s; r++)
        {
            x = MulMod(x, x, n);
            if (x == n - 1) { composite = false; break; }
        }
        if (composite) return false;
    }
    return true;
}

static ulong ModPow(ulong b, ulong e, ulong m)
{
    ulong result = 1 % m;
    b %= m;
    while (e > 0)
    {
        if ((e & 1) == 1) result = MulMod(result, b, m);
        b = MulMod(b, b, m);
        e >>= 1;
    }
    return result;
}

// Safe while m < 2^32: (m - 1)^2 < 2^64, so the product fits in ulong.
// For 64-bit n, use BigInteger or 128-bit multiplication instead.
static ulong MulMod(ulong a, ulong b, ulong m) => (a * b) % m;
```

## Deterministic Base Sets

Miller-Rabin is probabilistic in general, but fixed base sets are
proven deterministic below these bounds:

| Range of `n` | Bases that decide it |
| --- | --- |
| `n < 2,152,302,898,747` | 2, 3, 5, 7, 11 |
| `n < 3,474,749,660,383` | 2, 3, 5, 7, 11, 13, 17 |
| `n < 2^32` | 2, 7, 61 |
| `n < 2^64` | 2, 3, 5, 7, 11, 13, 17 (plus a few more; commonly the first 12 primes) |

For 64-bit integers the standard choice is the first 12 primes
(2 through 37), which is deterministic below 2^64.

## Worked Examples

- `561` (Carmichael) — the Fermat test with base 2 passes it, but
  Miller-Rabin with base 2 catches it: it is composite.
- `2047 = 23 × 89` — a strong pseudoprime to base 2, so base 2 alone
  is fooled; base 7 or 61 catches it.
- `2,147,483,647 = 2^31 − 1` (a Mersenne prime) — prime.
- `2,147,483,646` — even, composite.

## When to Use It

- Number-theory problems with large inputs (prime checks, prime
  generation, factorization pre-checks).
- Generating primes for RSA-style key material (with many random
  bases, the error probability is far below hardware failure rates).
- Anywhere trial division up to `sqrt(n)` is too slow — Miller-Rabin
  is O(log³ n) per round instead of O(sqrt(n)).

## Trade-Offs

- Modular multiplication overflows 64-bit arithmetic when `n`
  approaches 2^64 — use `BigInteger` or `UInt128` in that range.
- It is a *test*, not a proof for arbitrary-size integers: beyond the
  proven base sets, use enough random bases to push the error below
  any practical threshold (e.g. 40 rounds → error below 2^-80).
- For small `n` (below ~10^6), a sieve or trial division is simpler
  and faster. Miller-Rabin pays off once `n` is large.

## Key Takeaways

- Fermat's test alone is not enough — Carmichael numbers like 561
  pass it for every base.
- Miller-Rabin checks the square-root chain of `a^(n-1)`; a witness
  proves compositeness, and a composite has witnesses for at least
  3/4 of all bases.
- Fixed base sets are deterministic: {2, 7, 61} decides every
  integer below 2^32.
- 561 is caught by base 2; 2047 fools base 2 but not bases 7 and 61.
- Watch modular-multiplication overflow — use `ulong` below 2^32
  and `BigInteger` or 128-bit math above it.
