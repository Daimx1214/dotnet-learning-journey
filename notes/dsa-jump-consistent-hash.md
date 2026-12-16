# Jump Consistent Hash

Jump consistent hash, by Lamping and Veach, maps a 64-bit key hash to one of `n`
buckets numbered 0 to n-1. It needs no table, no ring, and no stored state: just
the key and the bucket count. Its key property is minimal movement: when the
bucket count grows from n to n+1, only about 1/(n+1) of keys change bucket, and
every key that moves lands in the new bucket.

## The Algorithm

The idea is to simulate adding buckets one at a time. A key's bucket when there
were `j` buckets can be computed from a pseudo-random sequence seeded by the
key: at each step, the key either stays in its current bucket or jumps to the
newest bucket, with probability 1/j of jumping when bucket j-1 is added. The
implementation computes the next jump directly instead of iterating every bucket.

```csharp
static int JumpConsistentHash(ulong key, int numBuckets)
{
    long b = -1, j = 0;
    while (j < numBuckets)
    {
        b = j;
        key = key * 2862933555777941757UL + 3037000493UL;
        j = (long)((b + 1) * (1.0 / ((key >> 33) + 1) * (1UL << 31)));
    }
    return (int)b;
}
```

The constants are from the original paper: a linear congruential generator
advances the key, and the high bits produce a uniform value in (0, 1] used to
compute how far `j` jumps. The loop runs about `ln(n)` iterations on average,
because jumps get longer as buckets are added, so mapping is fast even for
millions of buckets.

## Why Only 1/(n+1) of Keys Move

When bucket count grows from n to n+1, balance requires the new bucket to end up
holding 1/(n+1) of all keys, and minimal movement means exactly those keys move
and no others. Jump hash achieves this: a key moves only if its simulated jump
lands it in bucket n, which happens with probability 1/(n+1). Concretely,
growing from 4 to 5 buckets remaps about 1/5 = 20% of keys, all into bucket 4.
Growing from 9 to 10 buckets remaps about 1/10 = 10%, and from 99 to 100 only
about 1/100 = 1%. Compare this with `hash % n`, where changing n reshuffles
almost every key.

## Worked Example: Checking the Movement

Because the result for a given key depends only on the key and bucket count, the
mapping is consistent: `JumpConsistentHash(key, 5)` either equals
`JumpConsistentHash(key, 4)` or equals 4, never some other bucket. That property
is what makes it safe for sharding: adding a shard only pulls keys onto the new
shard, so caches and data placement for untouched keys stay valid. Removing the
last bucket is the mirror image: only its keys move, spreading over the rest.

```csharp
// Property check over many keys:
for (ulong key = 0; key < 100_000; key++)
{
    int before = JumpConsistentHash(key, 4);
    int after = JumpConsistentHash(key, 5);
    System.Diagnostics.Debug.Assert(after == before || after == 4);
}
```

Roughly 20,000 of those 100,000 keys (20%) should move to bucket 4, and each
bucket should hold about 20,000 keys in the 5-bucket mapping, since the hash is
uniform.

## Limitations

Buckets must be numbered consecutively and can only be added or removed at the
end: there is no way to remove bucket 2 of 5 while keeping the others, because
the algorithm's simulation assumes buckets arrive in order 0, 1, 2, and so on.
All buckets are also treated as equal capacity; there is no weighting. If you
need arbitrary node removal or weights, use rendezvous hashing or a ring with
virtual nodes instead. Jump hash fits systems where shards are added over time
and numbered, such as growing a set of cache servers or data partitions.

## Common Pitfalls

- Feeding a poorly distributed hash (for example sequential ids without hashing)
  breaks uniformity; pass a real 64-bit hash of the key.
- Expecting to remove a middle bucket: renumbering changes every mapping, so
  plan shard removal around removing the highest-numbered bucket.
- Using different implementations on different machines; the exact constants and
  arithmetic must match everywhere, including unsigned overflow behaviour.
- Forgetting that balance is statistical: with few keys, bucket loads can differ
  noticeably from the ideal 1/n share.

## Key Takeaways

- Jump consistent hash maps a key to 0..n-1 with no table and O(ln n) steps.
- Growing n to n+1 moves about 1/(n+1) of keys, all into the new bucket.
- Moved keys are exactly the new bucket's fair share, so load stays balanced.
- Buckets must be numbered and added/removed at the end; no weights or gaps.
- Use a good 64-bit hash of the key and identical code on every node.
