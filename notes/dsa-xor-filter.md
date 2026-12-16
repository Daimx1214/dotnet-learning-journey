# XOR Filters

An XOR filter is a static probabilistic membership structure: you build it once
from a known set of keys, then answer "is this key in the set?" with no false
negatives and a tunable false-positive rate. Graf and Lemire introduced it in
2020 as a faster, smaller alternative to Bloom and cuckoo filters for immutable
sets, such as the keys in a flushed database file.

## The XOR Invariant

The filter is an array `B` of about 1.23n slots for n keys, split into three
equal blocks. Each key hashes to one slot in each block, `h0`, `h1`, `h2`, and
has an `r`-bit fingerprint `fp(key)`. Construction fills the array so that for
every stored key:

```text
B[h0(key)] XOR B[h1(key)] XOR B[h2(key)] == fp(key)
```

Lookup recomputes the three slots and the fingerprint and checks the equality:

```csharp
bool Contains(ulong key)
{
    ulong h = Hash(key);
    int block = _slots.Length / 3;
    byte fp = Fingerprint(h);
    byte x = (byte)(_slots[Index(h, 0, block)]
                  ^ _slots[Index(h, 1, block) + block]
                  ^ _slots[Index(h, 2, block) + 2 * block]);
    return x == fp;
}
```

A stored key always satisfies the equation, so there are no false negatives. For
a key that was never stored, the XOR of the three slots is effectively a random
r-bit value, so it matches the fingerprint with probability 2^-r. With r = 8
that is 1/256 = 0.39%, and with r = 16 it is 1/65536, about 0.0015%.

## Construction by Peeling

Filling `B` means solving one equation per key, which is done by peeling. Think
of slots as vertices and keys as edges connecting their three slots. Repeatedly
find a slot used by exactly one remaining key, record that key with that slot,
and remove the key; this may create new single-use slots. If every key gets
peeled, assign slot values in reverse order: when a key is processed backwards,
two of its slots are already fixed (or still zero), so set the recorded slot to
`fp(key) XOR other1 XOR other2`, which makes its equation hold. If peeling gets
stuck with a cycle, retry construction with a different hash seed.

```text
peel order:   key A (slot 3), key B (slot 7), key C (slot 1)
assign order: C first, then B, then A   (reverse of peeling)
```

The 1.23 factor is the overhead that makes peeling succeed with high
probability: about 23% more slots than keys. For small sets, implementations
add a constant (the reference uses roughly 1.23n + 32 slots) so peeling does not
fail just because n is tiny.

## Worked Example: Space Versus a Bloom Filter

For n = 1,000,000 keys and r = 8, an XOR filter has about 1,230,000 slots of
8 bits, roughly 1.23 MB, or 9.84 bits per key, at a 0.39% false-positive rate.
An optimal Bloom filter needs about 1.44 x log2(1/epsilon) bits per key; for
epsilon = 1/256, log2(256) = 8, so about 1.44 x 8 = 11.52 bits per key, roughly
1.44 MB for the same keys. The XOR filter is smaller and its lookup is three
independent memory reads that can proceed in parallel, instead of several bit
probes scattered through a bit array.

## Versus Bloom and Cuckoo Filters

Bloom filters support incremental insertion and are trivial to implement, but
use more space and cannot delete. Cuckoo filters support deletion and insertion
after construction, but inserts can fail and need rehashing. XOR filters win on
space and lookup speed but are immutable: adding or removing a key means
rebuilding the whole filter from the full set, and construction needs the keys
up front plus temporary memory for peeling.

## Common Pitfalls

- Trying to insert into a built filter: there is no insert operation, because
  changing one slot breaks every equation that touches it.
- Using correlated hashes for the three blocks and fingerprint; derive them from
  one strong 64-bit hash with independent bit ranges or rotations.
- Sizing at exactly n slots: peeling will usually fail without the roughly 23%
  overhead.
- Treating a positive answer as proof of membership; it only means "probably",
  so confirm against the real data when correctness matters.

## Key Takeaways

- The invariant B[h0] XOR B[h1] XOR B[h2] == fingerprint defines membership.
- False-positive rate is 2^-r; r = 8 gives 0.39%, r = 16 gives about 0.0015%.
- Construction peels single-use slots, then assigns values in reverse order.
- About 1.23n slots are needed, roughly 9.84 bits per key at r = 8.
- Filters are immutable: rebuild to change the set, in exchange for speed and size.
