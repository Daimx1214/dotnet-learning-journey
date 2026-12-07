# Chinese Remainder Theorem

The Chinese Remainder Theorem (CRT) says that a system of
congruences with **pairwise coprime** moduli has exactly one
solution modulo the product of the moduli. In other words, knowing
`x` modulo each of several coprime numbers is the same as knowing
`x` modulo their product — the remainders can be combined, and
the combination is unique.

## The Constructive Proof

Given `x ≡ a_i (mod m_i)` for `i = 1..k` with pairwise coprime
`m_i`, let `M = m_1 · m_2 · ... · m_k` and `M_i = M / m_i`.
Since `gcd(M_i, m_i) = 1`, each `M_i` has a modular inverse
`t_i` with `M_i · t_i ≡ 1 (mod m_i)`. Then

```
x = Σ a_i · M_i · t_i   (mod M)
```

works, because every term except the `i`-th is a multiple of
`m_i`, and the `i`-th term is `a_i · 1 (mod m_i)`. Uniqueness
modulo `M` follows because the difference of two solutions is
divisible by every `m_i`, hence by their product.

```csharp
// Extended Euclid: returns (g, x, y) with a*x + b*y = g = gcd(a, b).
static (long G, long X, long Y) ExtGcd(long a, long b)
{
    if (b == 0) return (a, 1, 0);
    var (g, x1, y1) = ExtGcd(b, a % b);
    return (g, y1, x1 - (a / b) * y1);
}

static long ModInverse(long a, long m)
{
    var (g, x, _) = ExtGcd(a, m);
    if (g != 1) throw new ArgumentException("Not coprime — no inverse exists.");
    return ((x % m) + m) % m;
}

// Solves x ≡ a[i] (mod m[i]) for pairwise coprime moduli.
// Returns the unique solution modulo M = product of m[i].
static long Crt(long[] a, long[] m)
{
    long M = 1;
    foreach (long mi in m) M *= mi;

    long x = 0;
    for (int i = 0; i < a.Length; i++)
    {
        long Mi = M / m[i];
        long ti = ModInverse(Mi % m[i], m[i]);
        x = (x + a[i] * Mi * ti) % M;
    }
    return x;
}
```

## Worked Example

Solve `x ≡ 2 (mod 3)`, `x ≡ 3 (mod 5)`, `x ≡ 2 (mod 7)`.

- `M = 3 · 5 · 7 = 105`.
- `M_1 = 35`: `35 ≡ 2 (mod 3)`, inverse of 2 mod 3 is 2
  (2 · 2 = 4 ≡ 1). Term: `2 · 35 · 2 = 140`.
- `M_2 = 21`: `21 ≡ 1 (mod 5)`, inverse is 1. Term:
  `3 · 21 · 1 = 63`.
- `M_3 = 15`: `15 ≡ 1 (mod 7)`, inverse is 1. Term:
  `2 · 15 · 1 = 30`.
- `x = (140 + 63 + 30) mod 105 = 233 mod 105 = 23`.

Verify by hand: `23 mod 3 = 2` (23 = 7·3 + 2), `23 mod 5 = 3`
(23 = 4·5 + 3), `23 mod 7 = 2` (23 = 3·7 + 2). The solution is
**x = 23**, unique modulo 105 (the next solutions are 128, 233,
...).

## When to Use It

- Combining independent congruences into one — a staple of
  number-theory problems and CTF-style puzzles.
- RSA and cryptography: the CRT speeds up decryption by doing
  the work modulo `p` and `q` separately, then combining.
- Garner's algorithm / big-integer arithmetic: work modulo many
  small primes and reconstruct the large result with CRT.
- Scheduling problems where events repeat with coprime periods
  ("the next time all three align").

## The Coprime Requirement

If the moduli are **not** coprime, the system may have no
solution or many solutions. Example: `x ≡ 0 (mod 4)` and
`x ≡ 1 (mod 6)` is impossible — the first forces `x` even, the
second forces `x` odd, and no integer is both. The general fix
is to merge congruences pairwise with the extended Euclid
algorithm and check consistency at each step: two congruences
`x ≡ a (mod m)`, `x ≡ b (mod n)` are compatible exactly when
`a ≡ b (mod gcd(m, n))`.

## Key Takeaways

- CRT combines congruences with pairwise coprime moduli into one
  unique solution modulo the product of the moduli.
- The construction is `x = Σ a_i · M_i · t_i (mod M)`, where
  `M_i = M / m_i` and `t_i` is the inverse of `M_i` modulo `m_i`.
- Verified by hand: `x ≡ 2 (mod 3)`, `x ≡ 3 (mod 5)`,
  `x ≡ 2 (mod 7)` gives `x = 23` (23 mod 3 = 2, mod 5 = 3,
  mod 7 = 2), unique modulo 105.
- Non-coprime moduli need a generalised merge that checks
  consistency; a system can be unsolvable.
- Real uses: RSA decryption speed-up, reconstructing big integers
  from small-modulus residues, and aligning periodic events.
