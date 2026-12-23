# Catalan Numbers

The Catalan numbers `C_n = (1/(n+1)) * binom(2n, n)` count an astonishing variety of structures: ways to correctly parenthesize `n+1` factors, valid sequences of `n` pairs of brackets, binary trees with `n` internal nodes, triangulations of a convex polygon with `n+2` sides, and lattice paths from `(0,0)` to `(n,n)` that never cross above the diagonal. Recognizing a problem as Catalan is often the whole solution.

## Recurrence and Values

The defining recurrence is `C_0 = 1` and `C_{n+1} = sum_{i=0}^{n} C_i * C_{n-i}`, which comes from splitting a structure at its first "return" or root. The first values are `1, 1, 2, 5, 14, 42, 132, 429` for `n = 0..7` (verified from the binomial formula). There is also a multiplicative recurrence, `C_{n+1} = C_n * 2(2n+1)/(n+2)`, handy for computing one value iteratively without factorials. Growth is roughly `4^n / (n^(3/2) * sqrt(pi))`, so values explode quickly: `C_20 = 6564120420`, already beyond 32-bit range.

## Worked Example

How many valid bracket sequences use 3 pairs? `C_3 = 5`, and indeed they are `((()))`, `(()())`, `(())()`, `()(())`, and `()()()`. Using the recurrence: `C_3 = C_0*C_2 + C_1*C_1 + C_2*C_0 = 1*2 + 1*1 + 2*1 = 5`. The split interpretation: in a valid sequence, the first `(` matches some `)` after enclosing `i` pairs, leaving `n-1-i` pairs outside — exactly the convolution recurrence. The same count, 5, gives the triangulations of a convex pentagon and the binary trees with 3 internal nodes.

## C# Sketch

```csharp
// Catalan numbers modulo MOD via the O(n^2) recurrence,
// or exact values with BigInteger for moderate n.
using System.Numerics;

BigInteger Catalan(int n)
{
    var c = new BigInteger[n + 1];
    c[0] = 1;
    for (int i = 1; i <= n; i++)
    {
        BigInteger sum = 0;
        for (int j = 0; j < i; j++)
            sum += c[j] * c[i - 1 - j];
        c[i] = sum;
    }
    return c[n];
}

// Single value modulo a prime using factorials and modular inverse:
// C_n = fact[2n] * invFact[n] * invFact[n+1] % MOD
```

For a prime modulus, precomputing factorials and inverse factorials gives each `C_n` in `O(1)` after `O(n)` preprocessing, as long as `2n < MOD` so no factorial term vanishes modulo the prime.

## Complexity and Pitfalls

The recurrence is `O(n^2)` time and `O(n)` space; the factorial method is `O(n)` preprocessing and `O(1)` per query. Pitfalls: off-by-one errors are rampant — check whether your problem counts `C_n` or `C_{n-1}` by testing small cases (for example, binary trees with `n` nodes is `C_n`, triangulations of an `n`-gon is `C_{n-2}`). Also, exact values overflow `long` at `n = 36` or so, so use `BigInteger` or a modulus, and never compute `binom(2n, n)` by first forming huge factorials in fixed-width types.

## Recognizing Catalan Problems

A useful test: if a structure splits into two independent smaller structures of the same type, with sizes adding to `n - 1`, the count satisfies the Catalan recurrence. Dyck paths split at the first return to height zero; binary trees split at the root into left and right subtrees; polygon triangulations split at the triangle containing a fixed edge. Ballot / Bertrand-style arguments give another route to the closed form: total paths from `(0,0)` to `(n,n)` minus the "bad" paths that cross the diagonal, where reflection bijects bad paths with paths to `(n-1, n+1)`, counted by `binom(2n, n+1)`. Subtracting yields `binom(2n, n) - binom(2n, n+1) = binom(2n, n)/(n+1)`.

## Small Table for Sanity Checks

Keeping a few values in mind catches index errors fast:

- `n = 0..7`: `1, 1, 2, 5, 14, 42, 132, 429`
- `n = 8, 9, 10`: `1430, 4862, 16796`
- Ratio `C_{n+1} / C_n` approaches `4` from below.

If a brute-force enumeration for `n = 3` or `n = 4` does not produce `5` or `14`, the model of the problem is wrong, not the arithmetic.

## Key Takeaways

- `C_n = binom(2n, n) / (n+1)` counts bracket sequences, binary trees, triangulations, and Dyck paths.
- The convolution recurrence `C_{n+1} = sum C_i * C_{n-i}` mirrors splitting at the first matched pair or root.
- Values grow like `4^n`, so use `BigInteger` or modular arithmetic early.
- Always pin down the index offset with a tiny case before coding the formula.
