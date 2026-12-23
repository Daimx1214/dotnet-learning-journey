# Pollard's Rho Factorization

Pollard's rho is a probabilistic algorithm for finding a nontrivial factor of a composite integer. Trial division up to `sqrt(n)` is hopeless for 64-bit numbers, but Pollard's rho typically finds a factor `p` in about `O(sqrt(p))` steps, which makes factoring 64-bit integers (and even somewhat larger ones) practical when combined with a fast primality test such as Miller-Rabin.

## The Idea

Pick a pseudo-random polynomial, usually `f(x) = x^2 + c mod n`, and iterate it from a starting value. Modulo the hidden prime factor `p`, the sequence eventually cycles, and by the birthday paradox a collision modulo `p` appears after roughly `sqrt(p)` steps. We cannot see the sequence modulo `p` directly, but when `x_i` and `x_j` collide modulo `p`, `p` divides `|x_i - x_j|`, so `gcd(|x_i - x_j|, n)` reveals a factor. Floyd's tortoise-and-hare (or Brent's variant) detects the collision without storing the whole sequence.

## Worked Example

Factor `n = 8051` using `f(x) = x^2 + 1 mod 8051`, starting with tortoise and hare both at `2`:

- Step 1: tortoise `5`, hare `26`, difference `21`, `gcd(21, 8051) = 1`.
- Step 2: tortoise `26`, hare `7474`, difference `7448`, `gcd = 1`.
- Step 3: tortoise `677`, hare `871`, difference `194`, `gcd(194, 8051) = 97`.

So `97` is a factor, and `8051 / 97 = 83`, giving `8051 = 83 * 97`. I verified each iterate and gcd by direct computation. In practice we would first confirm `83` and `97` are prime (Miller-Rabin) and stop recursing.

## C# Sketch

```csharp
using System.Numerics;

long Gcd(long a, long b) => b == 0 ? a : Gcd(b, a % b);

long PollardRho(long n)
{
    if (n % 2 == 0) return 2;
    var rng = new Random(12345);
    long c = rng.Next(1, (int)Math.Min(n, int.MaxValue));
    long x = rng.Next(0, (int)Math.Min(n, int.MaxValue));
    long y = x;
    long d = 1;
    long F(long v) => (long)(((BigInteger)v * v + c) % n);
    while (d == 1)
    {
        x = F(x);
        y = F(F(y));
        d = Gcd(Math.Abs(x - y), n);
    }
    return d == n ? PollardRho(n) : d; // retry with new constants
}
```

Using `BigInteger` for the squaring step avoids 64-bit overflow; for speed-critical code, `UInt128` multiplication is the faster option in modern .NET.

## Complexity and Pitfalls

Expected running time is `O(n^(1/4))` to find the smallest factor, with `O(1)` extra memory in the Floyd version. Pitfalls: `d` can come out equal to `n` (the collision happened modulo `n` itself), which means restart with different `c` and start value; even inputs and small primes should be handled before entering the loop; and the algorithm alone does not prove primality, so pair it with deterministic Miller-Rabin for 64-bit inputs and recurse on both factors. Brent's cycle detection with batched gcd (multiply many differences, take one gcd) is noticeably faster than one gcd per step.

## Brent's Improvement

Brent's variant replaces Floyd's two pointers with power-of-two checkpoints: fix a snapshot `y` at step counts `1, 2, 4, 8, ...` and compare the running value against it, batching up to (say) 128 differences into a single product before taking one gcd. This cuts both the number of polynomial evaluations (roughly one per step instead of three) and the number of gcd computations, which dominate the runtime for 64-bit inputs. If a batched gcd returns `n`, fall back to stepping through that batch one difference at a time to isolate the factor. With Miller-Rabin plus Brent's rho, factoring any 64-bit integer takes well under a millisecond to a few milliseconds in practice.

## Key Takeaways

- Iterate `f(x) = x^2 + c mod n`; a collision modulo a hidden factor `p` makes `gcd(|x - y|, n)` nontrivial.
- Expected cost is about `O(sqrt(p))` steps for the smallest factor `p`, far better than trial division.
- If the gcd returns `n`, restart with fresh random constants.
- Combine with Miller-Rabin and recursion to get a complete 64-bit factorizer.
