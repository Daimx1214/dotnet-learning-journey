# XOR Basis (Linear Basis)

A set of numbers can be combined with xor to make many other
numbers. The **xor basis** (linear basis) is a small set of
vectors that spans exactly the same set of xor-combinations, with
one basis vector per bit position. It is Gaussian elimination
over GF(2), and once built it answers max-xor, independence and
counting questions in O(bits) time.

## Building the Basis

Insert each number from its highest set bit downwards: if a basis
vector already occupies that bit, xor it away and move to the
next lower bit. If the number reduces to 0, it was already a
combination of the basis — the set is linearly dependent. Each
basis vector keeps a distinct highest bit, so the basis has at
most one vector per bit (31 for 32-bit integers) and insertion is
O(bits).

```csharp
// Basis over GF(2): basis[b] has highest set bit b, or is 0.
class XorBasis
{
    private readonly long[] _basis = new long[63];

    public void Insert(long x)
    {
        for (int b = 62; b >= 0 && x != 0; b--)
        {
            if ((x & (1L << b)) == 0) continue;
            if (_basis[b] == 0) { _basis[b] = x; return; }
            x ^= _basis[b];
        }
    }

    // Largest value obtainable by xoring any subset.
    public long MaxXor()
    {
        long result = 0;
        for (int b = 62; b >= 0; b--)
            if ((result ^ _basis[b]) > result)
                result ^= _basis[b];
        return result;
    }

    public int Rank => _basis.Count(v => v != 0);
}
```

## Worked Example: Max Xor of {3, 10, 5, 25, 2, 8}

Insert in order, highest bit first:

- `3 = 00011`: highest bit 1 → `basis[1] = 3`.
- `10 = 01010`: highest bit 3 → `basis[3] = 10`.
- `5 = 00101`: highest bit 2 → `basis[2] = 5`.
- `25 = 11001`: highest bit 4 → `basis[4] = 25`.
- `2 = 00010`: bit 1 is taken, `2 ^ 3 = 1` → bit 0 is free →
  `basis[0] = 1`.
- `8 = 01000`: bit 3 is taken, `8 ^ 10 = 2`; bit 1 is taken,
  `2 ^ 3 = 1`; bit 0 is taken, `1 ^ 1 = 0` → dependent, discarded.

Basis: `{25, 10, 5, 3, 1}` — rank 5. Greedy max xor from the
highest bit:

- Start `0`; `0 ^ 25 = 25` (bigger, take it).
- `25 ^ 10 = 19` (smaller, skip).
- `25 ^ 5 = 28` (bigger, take it).
- `28 ^ 3 = 31` (bigger, take it).
- `31 ^ 1 = 30` (smaller, skip).

**Maximum xor = 31**, achieved by the subset `{25, 5, 3}`:
`25 ^ 5 = 28`, `28 ^ 3 = 31`. Check by hand: `25 = 11001`,
`5 = 00101`, `3 = 00011`; xoring gives `11111 = 31`. Since every
number is below 32, 31 (all five bits set) is the largest value
possible, confirming the answer. The greedy works because the
basis is in row-echelon form: deciding each bit from the top
down never harms a lower bit.

## What the Basis Answers

- **Max xor subset:** greedy from the highest bit, as above.
  O(bits).
- **Number of distinct xors:** if the rank is `r`, there are
  exactly `2^r` distinct subset xors. Here `r = 5`, so the set
  produces 32 distinct values — every number from 0 to 31, in
  this case.
- **Linear independence:** a number is independent of the set
  exactly when inserting it leaves a non-zero remainder; it is
  dependent when it reduces to 0 (like `8` above).
- **K-th smallest xor:** sort the basis into reduced form (each
  basis vector cleared of lower basis bits), then the k-th
  smallest xor is built from the bits of `k` — the basis in
  reduced form acts like a binary counter.
- **Can x be formed?** Reduce `x` against the basis; if it
  reaches 0, yes.

## When to Use It

- Maximum xor subarray / subset problems, and "xor of any
  subset" queries over a stream of numbers.
- Checking whether a set of vectors is linearly independent over
  GF(2) — the same idea generalises to any field.
- Counting distinct xor values, or finding the k-th smallest xor
  without enumerating subsets.
- Codeforces-style problems with xor queries: maintain the basis
  incrementally as numbers arrive.

## Trade-Offs

- The basis only tracks *which* xor values are reachable, not
  *which subset* produces them. To recover the subset, store the
  combination that built each basis vector.
- It works over GF(2) — xor, not addition. For sums, the
  analogue is a different structure (subset-sum DP).
- Insertion order does not matter for the span, but the greedy
  max-xor needs the basis vectors' highest bits to be distinct,
  which the insertion algorithm guarantees.

## Key Takeaways

- The xor basis is Gaussian elimination over GF(2): one vector
  per highest bit, insertion by xoring away taken bits.
- Verified by hand: from `{3, 10, 5, 25, 2, 8}` the basis is
  `{25, 10, 5, 3, 1}` (rank 5, `8` is dependent), and the
  maximum xor subset is `31 = 25 ^ 5 ^ 3`.
- With rank `r` there are exactly `2^r` distinct subset xors —
  here 32, i.e. every value 0–31.
- A number reduces to 0 against the basis exactly when it is
  already a combination of the set (linear dependence test).
- Greedy max-xor works top-down because the basis is in
  row-echelon form; to recover the subset, store each basis
  vector's combination.
