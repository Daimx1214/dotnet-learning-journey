# HyperLogLog Cardinality Estimation

Counting distinct values exactly needs memory proportional to
the number of distinct values — a `HashSet` of a billion user
IDs is not practical. **HyperLogLog** estimates the cardinality
with a small fixed memory: about 12 KB gives roughly 0.8%
relative error, no matter how many billions of distinct values
are seen. It is the standard tool behind "unique visitors"
counts, Redis `PFCOUNT`, and BigQuery `APPROX_COUNT_DISTINCT`.

## The Core Idea

Hash every value with a uniform hash. Look at the binary hash
and count the number of **leading zeroes** (plus one) — call it
`rho`. For a random hash, `rho = 1` happens with probability
1/2, `rho = 2` with probability 1/4, `rho = k` with probability
`2^-k`. So the largest `rho` seen over many values tells you
roughly how many values there were: if the maximum `rho` is
`k`, the cardinality is around `2^k`. One register gives a
wildly noisy estimate, so HyperLogLog uses many registers and
averages them.

## Registers and the Estimator

With precision `p`, there are `m = 2^p` registers, each one
byte. For each hashed value:

1. Take the first `p` bits as the register **index** `j`.
2. Count `rho` — the position of the first `1`-bit — in the
   remaining bits.
3. Set `M[j] = max(M[j], rho)`.

The estimate combines the registers with a **harmonic mean**,
which is robust against a single register that got lucky:

```text
E = alpha_m * m^2 / SUM( 2^-M[j] )   over all j
```

where `alpha_m` is a bias-correction constant: `0.673` for
`m = 16`, `0.697` for `m = 32`, `0.709` for `m = 64`, and
`0.7213 / (1 + 1.079 / m)` for `m >= 128`.

```csharp
// Minimal HyperLogLog: p = 14 gives m = 16384 registers.
class HyperLogLog
{
    private readonly byte[] _m;
    private const int P = 14;

    public HyperLogLog() => _m = new byte[1 << P];

    public void Add(string value)
    {
        uint hash = XXHash(value);          // any uniform 32-bit hash
        int j = (int)(hash >> (32 - P));    // first P bits: register
        uint w = hash << P;                 // remaining bits
        int rho = 1;
        while (rho <= 32 - P && (w & 0x8000_0000u) == 0)
        {
            rho++;
            w <<= 1;
        }
        if (rho > _m[j]) _m[j] = (byte)rho;
    }

    public double Estimate()
    {
        double sum = 0;
        int zeros = 0;
        foreach (byte r in _m)
        {
            sum += Math.Pow(2, -r);
            if (r == 0) zeros++;
        }
        double alpha = 0.7213 / (1 + 1.079 / _m.Length);
        double e = alpha * _m.Length * _m.Length / sum;

        // Small-range correction: linear counting when many
        // registers are still empty.
        if (e <= 2.5 * _m.Length && zeros > 0)
            return _m.Length * Math.Log((double)_m.Length / zeros);
        return e;
    }
}
```

## Error Bounds

The standard error is approximately **1.04 / sqrt(m)**. For
`p = 14` (`m = 16384`), that is `1.04 / 128 ≈ 0.81%`. Doubling
the registers halves the error but doubles the memory — the
trade-off is square-root, so there is little benefit beyond
`p = 14` to `16` (12–48 KB). The estimate is unbiased for
large cardinalities; for small ones (estimate below `2.5 · m`)
the **linear counting** correction above is used, and for very
large cardinalities near `2^32` a large-range correction applies.

## Worked Example

Toy version with `p = 2`, so `m = 4` registers, and 8-bit toy
hashes (the first 2 bits are the index, `rho` is the position
of the first `1` in the remaining 6 bits):

| value | hash     | index | remaining | rho | register |
|-------|----------|-------|-----------|-----|----------|
| a     | 00101101 | 0     | 101101    | 1   | M[0] = 1 |
| b     | 01100110 | 1     | 100110    | 1   | M[1] = 1 |
| c     | 10010001 | 2     | 010001    | 2   | M[2] = 2 |
| d     | 11100010 | 3     | 100010    | 1   | M[3] = 1 |
| e     | 00011100 | 0     | 011100    | 2   | M[0] = 2 |

Final registers: `M = [2, 1, 2, 1]`. True distinct count is 5.

```text
SUM(2^-M[j]) = 2^-2 + 2^-1 + 2^-2 + 2^-1
             = 0.25 + 0.5 + 0.25 + 0.5 = 1.5
E = 0.673 * 4^2 / 1.5 = 0.673 * 16 / 1.5 ≈ 7.18
```

The estimate is 7.18 against a true count of 5 — a large error,
but `m = 4` is far too small for real use; it only shows the
mechanics. With `m = 16384` the same formula lands within about
1% of the truth. Note the raw estimate here is below `2.5 * m
= 10`, so the small-range correction would apply, but every
register is non-empty, so linear counting cannot improve it —
another symptom of a toy-sized `m`.

## When to Use It

- Unique-visitor, unique-device, or unique-search-term counts
  at web scale, where exact storage is unaffordable.
- Distributed counting: registers from many machines merge by
  taking the element-wise maximum, so sketches combine exactly.
- Any "how many distinct X" question where ~1% error is
  acceptable and the answer must fit in kilobytes.

## Trade-Offs

- It estimates a count only: it cannot list the distinct
  values, test membership, or intersect two sets exactly.
- It needs a good uniform hash; a biased hash biases the
  estimate. (Redis and most libraries use a 64-bit hash.)
- Merging is exact for unions, but there is no equivalent
  operation for set difference or intersection.

## Key Takeaways

- HyperLogLog hashes each value, uses the first `p` bits to
  pick one of `m = 2^p` registers, and stores the longest run
  of leading zeroes seen in that register.
- The estimate is `alpha_m * m^2 / SUM(2^-M[j])`, a harmonic
  mean over the registers.
- Standard error is about `1.04 / sqrt(m)`; `p = 14`
  (16,384 registers, ~16 KB) gives roughly 0.8% error.
- In the toy example with `m = 4` and registers `[2, 1, 2, 1]`,
  the estimate is about 7.18 against a true count of 5 — the
  formula is exact, the error comes from the tiny `m`.
- Registers merge by element-wise maximum, so sketches from
  many machines combine into one sketch for free.
