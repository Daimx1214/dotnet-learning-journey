# Extended Euclidean Algorithm

The Euclidean algorithm computes `gcd(a, b)` by repeated remainders. The extended version also finds Bézout coefficients `x, y` such that `a*x + b*y = gcd(a, b)`. That extra output is what makes it indispensable: it yields modular inverses, solves linear Diophantine equations, and underpins RSA key generation and CRT constructions.

## How It Works

Run Euclid's algorithm while tracking how each remainder is expressed as a combination of the original `a` and `b`. Recursively: if `b = 0`, then `gcd = a` with coefficients `(1, 0)`. Otherwise, suppose `g = b*x1 + (a mod b)*y1` from the recursive call. Since `a mod b = a - (a/b)*b`, substituting gives `g = a*y1 + b*(x1 - (a/b)*y1)`, so the coefficients for `(a, b)` are `(y1, x1 - (a/b)*y1)`. An iterative version carries the same update in a loop and avoids recursion depth concerns.

## Worked Example

Compute `gcd(240, 46)`. The remainder chain is `240 = 5*46 + 10`, `46 = 4*10 + 6`, `10 = 1*6 + 4`, `6 = 1*4 + 2`, `4 = 2*2 + 0`, so the gcd is `2`. Back-substituting (or running the coefficient updates) gives `x = -9, y = 47`: check `-9*240 + 47*46 = -2160 + 2162 = 2`. I verified this identity directly.

Modular inverse example: find the inverse of `17` modulo `43`. Extended Euclid gives `17*(-5) + 43*2 = 1`, so the inverse is `-5 mod 43 = 38`. Check: `17 * 38 = 646 = 15*43 + 1`, yes. The inverse exists exactly when `gcd(a, m) = 1`; if the gcd is not 1, no inverse exists and the algorithm tells you so.

## C# Sketch

```csharp
// Returns g = gcd(a, b) and coefficients x, y with a*x + b*y = g.
long ExtGcd(long a, long b, out long x, out long y)
{
    if (b == 0) { x = 1; y = 0; return a; }
    long g = ExtGcd(b, a % b, out long x1, out long y1);
    x = y1;
    y = x1 - (a / b) * y1;
    return g;
}

long ModInverse(long a, long mod)
{
    long g = ExtGcd(a, mod, out long x, out _);
    if (g != 1) throw new ArgumentException("Inverse does not exist.");
    return ((x % mod) + mod) % mod;
}
```

For solving `a*x + b*y = c`: a solution exists iff `gcd(a, b)` divides `c`; scale the Bézout coefficients by `c / g`, and the general solution adds multiples of `(b/g, -a/g)`.

## Complexity and Pitfalls

Running time is `O(log min(a, b))` steps, same as plain Euclid, with `O(log)` recursion depth. Pitfalls: coefficients can be negative and as large as the inputs in magnitude, so normalize modular inverses into `[0, mod)`; with `long` inputs near `9 * 10^18`, intermediate products like `(a / b) * y1` can overflow, so use `Int128` or `BigInteger` for full 64-bit safety; and handle negative inputs by taking absolute values first and fixing coefficient signs afterwards. For prime moduli, Fermat's little theorem (`a^(p-2)`) also gives inverses, but extended Euclid is faster and works for any coprime modulus.

## Worked Coefficient Table

The iterative version maintains rows `(r, s, t)` with the invariant `r = a*s + b*t`. For `a = 240, b = 46` the rows evolve as: `(240, 1, 0)`, `(46, 0, 1)`, then quotient `5` gives `(10, 1, -5)`, quotient `4` gives `(6, -4, 21)`, quotient `1` gives `(4, 5, -26)`, quotient `1` gives `(2, -9, 47)`. The last nonzero remainder row is exactly the Bézout identity found above, which makes the iterative form easy to debug: print the rows and check the invariant at each step. It also shows why coefficients stay bounded by roughly the size of the inputs.

## Where It Shows Up

- Modular inverses in combinatorics (factorials modulo a prime) and in RSA, where the private exponent is the inverse of `e` modulo `phi(n)`.
- Chinese Remainder Theorem constructions, which need inverses of the partial products modulo each modulus.
- Lattice and geometry problems: points on a segment between integer lattice points are counted using `gcd` of the coordinate differences, and Bézout coefficients give a perpendicular lattice vector.
- Fraction simplification and rational reconstruction, where the coefficient sequence mirrors continued-fraction convergents.

In each case the pattern is the same: a gcd alone is not enough, you need the coefficients that witness it.

## Key Takeaways

- Extended Euclid returns Bézout coefficients with `a*x + b*y = gcd(a, b)` in `O(log)` steps.
- When `gcd(a, m) = 1`, the coefficient `x` normalized mod `m` is the modular inverse of `a`.
- Linear Diophantine `a*x + b*y = c` is solvable iff `gcd(a, b)` divides `c`.
- Watch sign normalization and overflow for large inputs.
