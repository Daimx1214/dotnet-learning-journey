# Modular Arithmetic Basics

Most counting and number-theory problems ask for the answer
**modulo M**, usually `1_000_000_007` (10⁹+7, prime) or `998_244_353`
(prime). The modulus keeps numbers small, but every operation has to
respect it — especially division, which does not work the way it
does on plain integers.

## The Rules

For a modulus `m`, write `a ≡ b (mod m)` when `m` divides `a − b`.

- **Addition/subtraction:** `(a + b) % m`, `(a − b + m) % m`.
  In C# the `%` operator can return a negative result, so always add
  `m` before taking the modulus after a subtraction.
- **Multiplication:** `(a * b) % m`. Watch the overflow: if `a` and
  `b` are near `m`, the product needs 64-bit arithmetic even when
  `m` fits in 32 bits.
- **Division:** there is no direct division. `a / b (mod m)` means
  `a · b⁻¹ (mod m)`, where `b⁻¹` is the **modular inverse** — the
  number `x` with `b · x ≡ 1 (mod m)`. It exists only when `b` and
  `m` are coprime.

```csharp
const long Mod = 1_000_000_007;

static long Add(long a, long b) => (a + b) % Mod;
static long Sub(long a, long b) => (a - b + Mod) % Mod;
static long Mul(long a, long b) => (a * b) % Mod;

// Binary exponentiation: a^e mod m in O(log e) multiplications.
static long ModPow(long a, long e, long m)
{
    long result = 1 % m;
    a %= m;
    while (e > 0)
    {
        if ((e & 1) == 1) result = result * a % m;
        a = a * a % m;
        e >>= 1;
    }
    return result;
}
```

## Modular Inverse

Two ways to get `b⁻¹ (mod m)`:

1. **Fermat's little theorem** — when `m` is prime and `b` is not a
   multiple of `m`, `b⁻¹ ≡ b^(m−2) (mod m)`. One `ModPow` call,
   O(log m). This is the usual choice for 10⁹+7.
2. **Extended Euclidean algorithm** — works for any `m` coprime to
   `b`, prime or not. It finds `x, y` with `b·x + m·y = gcd(b, m) = 1`,
   and `x mod m` is the inverse.

```csharp
// Inverse when Mod is prime: b^(Mod - 2) mod Mod.
static long ModInverse(long b) => ModPow(b, Mod - 2, Mod);

// Inverse for any modulus coprime to b (extended Euclid).
static long ModInverseGeneral(long b, long m)
{
    long oldR = b, r = m, oldS = 1, s = 0;
    while (r != 0)
    {
        long q = oldR / r;
        (oldR, r) = (r, oldR - q * r);
        (oldS, s) = (s, oldS - q * s);
    }
    if (oldR != 1) throw new ArgumentException("b and m are not coprime.");
    return (oldS % m + m) % m;
}
```

## Combinations Modulo a Prime

`nCr mod p` for many queries: precompute factorials and inverse
factorials once, then each query is O(1).

```csharp
// Precompute factorials and inverse factorials up to maxN.
static (long[] fact, long[] invFact) PrecomputeFactorials(int maxN, long mod)
{
    var fact = new long[maxN + 1];
    var invFact = new long[maxN + 1];
    fact[0] = 1;
    for (int i = 1; i <= maxN; i++) fact[i] = fact[i - 1] * i % mod;
    invFact[maxN] = ModPow(fact[maxN], mod - 2, mod);
    for (int i = maxN; i > 0; i--) invFact[i - 1] = invFact[i] * i % mod;
    return (fact, invFact);
}

static long NCr(int n, int r, long[] fact, long[] invFact, long mod)
{
    if (r < 0 || r > n) return 0;
    return fact[n] * invFact[r] % mod * invFact[n - r] % mod;
}
```

## Common Mistakes

- **Negative remainders in C#:** `-3 % 5` is `-3`, not `2`. Always
  normalize with `(x % m + m) % m`.
- **Overflow in multiplication:** `1_000_000_006 * 1_000_000_006`
  overflows `int` and is close to overflowing `long` only when the
  modulus is near 2^31 — use `long` for 10⁹+7 work and `BigInteger`
  or 128-bit math for larger moduli.
- **Dividing before taking the modulus:** `(a / b) % m` is *not*
  equal to `a · b⁻¹ mod m` in general. Multiply by the inverse
  instead of dividing.
- **Using the inverse when it does not exist:** `b⁻¹ mod m` needs
  `gcd(b, m) = 1`. With a composite modulus, check coprimality or
  the extended Euclid call will fail.

## Why 1,000,000,007?

It is prime, it fits in a signed 32-bit integer, and the product of
two numbers below it fits in a signed 64-bit integer — so `long`
arithmetic never overflows. `998_244_353` is the other common choice:
it is also prime, and it is NTT-friendly (it equals `119 · 2^23 + 1`),
which is why number-theoretic-transform solutions use it.

## Key Takeaways

- Addition, subtraction and multiplication work directly under the
  modulus; division does not — multiply by the modular inverse.
- For a prime modulus, the inverse is `b^(p-2) mod p`; for any
  modulus coprime to `b`, the extended Euclidean algorithm finds it.
- Precompute factorials and inverse factorials once, then every
  `nCr mod p` query is O(1).
- In C# the `%` operator can return a negative result — normalize
  with `(x % m + m) % m` after subtractions.
- 1,000,000,007 is prime, fits in `int`, and products below it fit
  in `long` — which is why it is the default modulus.
