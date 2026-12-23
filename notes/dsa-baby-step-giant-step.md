# Baby-Step Giant-Step (Discrete Logarithm)

Baby-step giant-step solves the discrete logarithm problem: given `a`, `b`, and prime `p`, find `x` such that `a^x = b (mod p)`. Brute force tries every exponent up to `p`, but this meet-in-the-middle algorithm needs only about `sqrt(p)` time and memory, which is the difference between impossible and easy for moderately sized moduli.

## The Idea

Let `m = ceil(sqrt(p))` and write the unknown exponent as `x = i*m - j`, where `0 <= j < m`. Then `a^x = b` rearranges to `a^(i*m) = b * a^j (mod p)`. The right side depends only on `j` (the "baby steps"), and the left side only on `i` (the "giant steps"). Store all baby-step values in a hash map, then walk the giant steps until one matches a stored value; that collision hands you `x = i*m - j`.

## Worked Example

Solve `2^x = 13 (mod 29)`. Here `m = ceil(sqrt(29)) = 6`, and `2^6 = 64 = 6 (mod 29)`.

Baby steps, `13 * 2^j mod 29` for `j = 0..5`: `13, 26, 23, 17, 5, 10`.

Giant steps, `(2^6)^i = 6^i mod 29` for `i = 0..5`: `1, 6, 7, 13, 20, 4`.

The value `13` appears as a baby step at `j = 0` and as a giant step at `i = 3`, so `x = i*m - j = 3*6 - 0 = 18`. Check: `2^18 mod 29 = 13`, which I verified by direct computation. (Since the order of `2` modulo `29` is `28`, `x = 18` is the unique solution below `28`.)

## C# Sketch

```csharp
long ModPow(long a, long e, long mod)
{
    long r = 1 % mod;
    a %= mod;
    while (e > 0)
    {
        if ((e & 1) == 1) r = r * a % mod;
        a = a * a % mod;
        e >>= 1;
    }
    return r;
}

long DiscreteLog(long a, long b, long p)
{
    long m = (long)Math.Ceiling(Math.Sqrt(p));
    var table = new Dictionary<long, long>();
    long cur = b % p;
    for (long j = 0; j < m; j++)
    {
        table.TryAdd(cur, j);          // baby steps: b * a^j
        cur = cur * a % p;
    }
    long factor = ModPow(a, m, p);    // giant-step multiplier a^m
    cur = 1;
    for (long i = 0; i <= m; i++)
    {
        if (table.TryGetValue(cur, out long j))
            return i * m - j;          // a^(i*m) = b * a^j
        cur = cur * factor % p;
    }
    return -1; // no solution
}
```

Note this version assumes `a` and `p` are coprime so the rearrangement is valid; the general case (non-coprime `a`, `p`) needs extra reduction steps dividing out common factors.

## Complexity and Pitfalls

Time and memory are both `O(sqrt(p))`, which handles `p` up to about `10^12` comfortably and `10^18` only with serious optimization or a low-memory variant like Pollard's kangaroo. Pitfalls: the answer returned may not be the smallest non-negative solution if duplicate baby-step values overwrite each other, so keep the first `j` stored per value (as `TryAdd` does); watch for `b = 1`, where `x = 0` should be found immediately; and remember multiplication of two residues can overflow `long` when `p` approaches `10^18`, so use `Int128`/`UInt128` there.

## Key Takeaways

- Split `x = i*m - j` with `m = ceil(sqrt(p))` to turn discrete log into a collision search.
- Baby steps fill a hash map; giant steps probe it — total `O(sqrt(p))` time and space.
- Keep the smallest `j` per value to get the smallest solution.
- Use 128-bit multiplication for large moduli to avoid overflow.
