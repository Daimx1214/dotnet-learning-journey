# Matrix Exponentiation

A linear recurrence like Fibonacci can be computed in O(n) by
iterating, or in **O(log n)** by raising a matrix to a power. The
trick is that one step of the recurrence is a matrix
multiplication, and repeated steps are powers of that matrix —
computed fast with binary (square-and-multiply) exponentiation.

## The Fibonacci Matrix

The recurrence `F(n) = F(n-1) + F(n-2)` with `F(0) = 0, F(1) = 1`
is one step of this matrix:

```
| F(n+1) |   | 1  1 |   | F(n)   |
| F(n)   | = | 1  0 | · | F(n-1) |
```

So `[[1,1],[1,0]]^n` applied to `[F(1), F(0)] = [1, 0]` gives
`[F(n+1), F(n)]`. Equivalently, the top-right entry of the
matrix power is `F(n)`:

```
M^n = | F(n+1)  F(n)   |
      | F(n)    F(n-1) |
```

Binary exponentiation computes `M^n` in O(log n) matrix
multiplications; each 2×2 multiplication is constant work, so the
whole thing is O(log n).

```csharp
// 2x2 matrix multiplication, mod m to keep numbers small.
static long[,] Mul(long[,] a, long[,] b, long m)
{
    var c = new long[2, 2];
    for (int i = 0; i < 2; i++)
        for (int j = 0; j < 2; j++)
            c[i, j] = (a[i, 0] * b[0, j] + a[i, 1] * b[1, j]) % m;
    return c;
}

static long Fib(long n, long m)
{
    // Returns F(n) mod m. M = [[1,1],[1,0]].
    long[,] result = { { 1, 0 }, { 0, 1 } }; // identity
    long[,] baseM = { { 1, 1 }, { 1, 0 } };

    while (n > 0)
    {
        if ((n & 1) == 1) result = Mul(result, baseM, m);
        baseM = Mul(baseM, baseM, m);
        n >>= 1;
    }
    // result = M^n, whose top-right entry is F(n).
    return result[0, 1];
}
```

## Worked Examples (Verified by Hand)

Fibonacci sequence: `0, 1, 1, 2, 3, 5, 8, 13, 21, 34, 55, 89,
144, 233, 377, 610, 987, 1597, 2584, 4181, 6765`.

- `F(10) = 55` — check by the recurrence: `F(9) + F(8) = 34 + 21
  = 55`.
- `F(20) = 6765` — check: `F(19) + F(18) = 4181 + 2584 = 6765`.

Matrix check for a small power: `M^2 = [[2,1],[1,1]]` and
`M^3 = M^2 · M = [[3,2],[2,1]]`; the top-right entries are
`F(2) = 1` and `F(3) = 2`, as expected.

## Beyond Fibonacci

Any linear recurrence with constant coefficients becomes a matrix
power. For `T(n) = a·T(n-1) + b·T(n-2) + c·T(n-3)`, the companion
matrix is 3×3 and exponentiation is still O(log n). This is the
standard tool for:

- Fibonacci-style problems with huge `n` (up to 10^18) and a
  modulus, e.g. `F(n) mod 1_000_000_007`.
- Counting paths of length `n` in a graph: the adjacency matrix
  raised to `n` counts walks between every pair of vertices.
- Linear recurrences in dynamic programming where `n` is far too
  large to iterate.

## Trade-Offs

- For small `n`, plain iteration is simpler and faster — the
  matrix setup only pays off for large `n`.
- Without a modulus, values overflow 64-bit integers quickly
  (`F(93)` already exceeds `long.MaxValue`); use `BigInteger` or
  take the result mod `m`.
- Matrix exponentiation only works for *linear* recurrences with
  constant coefficients — it cannot handle recurrences like
  `T(n) = T(n/2) + n`.

## Key Takeaways

- One step of a linear recurrence is a matrix multiplication, so
  `n` steps are a matrix power, computed in O(log n) by binary
  exponentiation.
- The Fibonacci matrix is `[[1,1],[1,0]]`, and `M^n` has `F(n)`
  as its top-right entry.
- Verified by hand: `F(10) = 55` (34 + 21) and `F(20) = 6765`
  (4181 + 2584).
- The same idea counts length-`n` walks via adjacency-matrix
  powers and handles any constant-coefficient linear recurrence.
- Take results modulo `m` to avoid overflow; `F(93)` already
  overflows a 64-bit integer.
