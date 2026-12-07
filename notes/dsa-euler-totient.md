# Euler's Totient Function

Euler's totient function `φ(n)` counts the integers from 1 to `n`
that are **coprime** to `n` — that share no common factor with `n`
other than 1. It is the workhorse of RSA (the private key depends on
`φ(p·q)`), of Euler's theorem, and of counting problems where "how
many numbers below n are coprime to n" is the question being asked.

## Counting Coprime Residues by Hand

`φ(12) = 4`: the residues 1..12 coprime to 12 are 1, 5, 7, 11.
(2, 3, 4, 6, 8, 9, 10 share a factor 2 or 3 with 12; 12 itself
shares 12.)

`φ(36) = 12`: the residues coprime to 36 are 1, 5, 7, 11, 13, 17,
19, 23, 25, 29, 31, 35 — twelve of them.

`φ(7) = 6`: 7 is prime, so every residue 1..6 is coprime to it.
In general `φ(p) = p − 1` for prime `p`.

`φ(1) = 1`: by convention, `gcd(1, 1) = 1`, so the single residue 1
counts. This convention makes formulas like the sum below work out.

## The Product Formula

If `n` has distinct prime factors `p1, p2, ..., pk`, then:

```
φ(n) = n · (1 − 1/p1) · (1 − 1/p2) · ... · (1 − 1/pk)
```

Intuition: start with all `n` residues, throw out the `1/p` of them
divisible by each prime factor, and inclusion–exclusion handles the
overlaps — which is why only *distinct* primes appear.

Check against the hand counts:

- `φ(12)`: 12 = 2² · 3, so φ(12) = 12 · (1 − 1/2) · (1 − 1/3)
  = 12 · (1/2) · (2/3) = **4** ✓
- `φ(36)`: 36 = 2² · 3², so φ(36) = 36 · (1/2) · (2/3) = **12** ✓
- `φ(7)`: 7 · (1 − 1/7) = 7 · (6/7) = **6** ✓
- `φ(360)`: 360 = 2³ · 3² · 5, so φ(360) = 360 · (1/2) · (2/3) ·
  (4/5) = 360 · 8/30 = **96**

## Computing φ for a Range: The Sieve

Factoring each `n` separately is slow. To compute `φ(1..N)` at once,
start with `φ[i] = i` and, for each prime `p`, multiply `φ` of every
multiple of `p` by `(p − 1)/p`:

```csharp
// Sieve for φ(1) .. φ(n) in O(n log log n).
static int[] TotientSieve(int n)
{
    int[] phi = new int[n + 1];
    for (int i = 0; i <= n; i++) phi[i] = i;

    for (int p = 2; p <= n; p++)
    {
        if (phi[p] != p) continue; // not prime: already reduced
        for (int multiple = p; multiple <= n; multiple += p)
            phi[multiple] -= phi[multiple] / p; // multiply by (p-1)/p
    }
    return phi;
}
```

For `n = 10` this gives φ = [–, 1, 1, 2, 2, 4, 2, 6, 4, 6, 4]
for 1..10. Hand-check a few: φ(8) = 4 (residues 1, 3, 5, 7),
φ(9) = 6 (1, 2, 4, 5, 7, 8), φ(10) = 4 (1, 3, 7, 9). The sum
φ(1) + ... + φ(10) = 1 + 1 + 2 + 2 + 4 + 2 + 6 + 4 + 6 + 4 = **32**.

## Why It Matters

- **Euler's theorem:** if `gcd(a, n) = 1`, then `a^φ(n) ≡ 1 (mod n)`.
  Fermat's little theorem is the special case `n` prime.
- **RSA:** with `n = p·q`, the key generation uses
  `φ(n) = (p − 1)(q − 1)`. The public exponent `e` must be coprime
  to `φ(n)`, and the private exponent `d` is `e⁻¹ mod φ(n)`.
  For example, p = 5, q = 11: n = 55, φ(55) = 4 · 10 = 40.
- **Counting:** the sum `φ(1) + φ(2) + ... + φ(n)` counts the
  reduced fractions between 0 and 1 with denominator at most `n`
  (the Farey sequence), and `φ(n)` counts the primitive `n`-th
  roots of unity.

## Useful Properties

- **Multiplicative:** if `gcd(m, n) = 1`, then
  `φ(m·n) = φ(m)·φ(n)`. Check: φ(4) · φ(9) = 2 · 6 = 12 = φ(36) ✓.
- **Prime powers:** `φ(p^k) = p^k − p^(k−1)`. Check: φ(8) = 8 − 4
  = 4 ✓, φ(9) = 9 − 3 = 6 ✓.
- **Sum over divisors:** the divisors of `n` satisfy
  `Σ φ(d) = n`. Check for n = 12: divisors 1, 2, 3, 4, 6, 12 give
  1 + 1 + 2 + 2 + 2 + 4 = **12** ✓.
- **Even `n`:** for `n > 2`, `φ(n)` is always even.

## Key Takeaways

- `φ(n)` counts residues 1..n coprime to `n`: φ(12) = 4, φ(36) = 12,
  φ(7) = 6, φ(1) = 1 — each verified by hand-counting.
- Product formula: `φ(n) = n · Π (1 − 1/p)` over the distinct
  prime factors of `n`; e.g. φ(360) = 96.
- A sieve computes all of φ(1..n) in O(n log log n) — no factoring
  needed per number.
- It powers Euler's theorem and RSA: for n = p·q,
  φ(n) = (p − 1)(q − 1).
- Hand-checkable identities: φ is multiplicative on coprime pairs,
  φ(p^k) = p^k − p^(k−1), and the divisor sum Σ φ(d) = n.
