# Inclusion-Exclusion Principle

Inclusion-exclusion counts the size of a union of sets by adding the sizes of individual sets, subtracting pairwise intersections, adding back triple intersections, and so on with alternating signs. It is the tool of choice whenever counting "at least one of these properties" is hard but counting "all of a chosen subset of properties" is easy — divisibility counting, derangements, surjections, and counting numbers coprime to `n` all fit this pattern.

## The Formula

For sets `A_1, ..., A_k`:

`|union A_i| = sum |A_i| - sum |A_i ∩ A_j| + sum |A_i ∩ A_j ∩ A_l| - ... + (-1)^(k+1) |A_1 ∩ ... ∩ A_k|`

Each element belonging to exactly `t` sets is counted `binom(t,1) - binom(t,2) + ... = 1` time, which is why the alternating signs work. With `k` properties there are `2^k - 1` nonempty subsets, so the method is practical up to about `k = 20-25` with bitmask iteration.

## Worked Example

Count integers from `1` to `100` divisible by `2`, `3`, or `5`:

- Singles: `floor(100/2) + floor(100/3) + floor(100/5) = 50 + 33 + 20 = 103`
- Pairs: `floor(100/6) + floor(100/10) + floor(100/15) = 16 + 10 + 6 = 32`
- Triple: `floor(100/30) = 3`

Total: `103 - 32 + 3 = 74`. I verified this by direct computation. Note the intersections correspond to divisibility by the least common multiple of the chosen divisors, which here equals the product since `2, 3, 5` are pairwise coprime; in general you must use the lcm, not the product.

## C# Sketch

```csharp
// Count numbers in [1, n] divisible by at least one of the divisors.
long CountDivisible(long n, long[] d)
{
    int k = d.Length;
    long total = 0;
    for (int mask = 1; mask < (1 << k); mask++)
    {
        long l = 1;
        int bits = 0;
        bool overflow = false;
        for (int i = 0; i < k; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            bits++;
            long g = Gcd(l, d[i]);
            // l = lcm(l, d[i]), but bail out if it exceeds n
            if (l / g > n / d[i]) { overflow = true; break; }
            l = l / g * d[i];
        }
        if (overflow) continue; // floor(n / l) would be 0
        long term = n / l;
        total += (bits % 2 == 1) ? term : -term;
    }
    return total;
}

long Gcd(long a, long b) => b == 0 ? a : Gcd(b, a % b);
```

## Complexity and Pitfalls

The subset enumeration is `O(2^k * k)` time and `O(1)` extra space. Pitfalls: forgetting the lcm and using the product when divisors share factors (for example `6` and `10` intersect at multiples of `30`, not `60`); overflow when forming lcms, handled above by early exit once the lcm exceeds `n`; and sign errors — odd-sized subsets add, even-sized subsets subtract. When `k` is large but the sets have structure (like prime divisors), the Möbius function gives the same alternating sum more efficiently.

## Key Takeaways

- Alternate adding and subtracting intersection sizes over all nonempty subsets of properties.
- For divisibility, each subset contributes `floor(n / lcm)` with sign by subset parity.
- Cost is `O(2^k)`, so it suits up to roughly 20-25 properties.
- Guard lcm computations against overflow by capping at `n`.
