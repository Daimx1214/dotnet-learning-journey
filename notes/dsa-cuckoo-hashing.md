# Cuckoo Hashing

A normal open-addressing hash table degrades badly as it fills up:
probing chains get longer and a lookup can cost O(n) in the worst
case. Cuckoo hashing fixes that by giving every key **two** possible
slots, from two independent hash functions `h1` and `h2`. A key lives
in exactly one of its two slots, so a lookup checks at most two
places — **O(1) worst case**, not just on average.

The price is paid at insertion time. If both of a new key's slots are
taken, the new key evicts the key sitting in one slot, and the evicted
key moves to *its* other slot, possibly evicting another key, and so
on — a displacement walk, like a cuckoo chick pushing other eggs out
of the nest.

## The Two Hash Functions

```csharp
int h1(int key) => key % TableSize;          // first home
int h2(int key) => 1 + (key % (TableSize - 1)); // second home, never 0-based clash with h1's range
```

The two functions must be independent: if `h1(k) == h2(k)` for some
key, that key effectively has only one home and the whole scheme
breaks down for it. A common choice is two different families, e.g.
`h1(k) = k mod m` and `h2(k) = (k / m) mod m`, or two seeded hashes
such as `HashCode.Combine(k, seed1)` and `HashCode.Combine(k, seed2)`.

## Insertion and the Displacement Walk

Inserting a key tries `h1` first. If that slot is occupied, the
occupant is evicted to its other slot, which may evict another key,
and so on. The walk is bounded: if it runs longer than a small
threshold (say 50 steps, or a few times `log n`), the table assumes
it is stuck in a cycle and **rehashes** — it picks two fresh hash
functions and re-inserts every key.

Worked example with `TableSize = 11`, `h1(k) = k % 11` and
`h2(k) = 1 + (k % 10)`:

| Step | Key | `h1` | `h2` | What happens |
| --- | --- | --- | --- | --- |
| 1 | 12 | 1 | 3 | Slot 1 is free: 12 goes to slot 1. |
| 2 | 23 | 1 | 4 | Slot 1 holds 12: evict 12 to its other slot, 3. 23 goes to slot 1. |
| 3 | 34 | 1 | 5 | Slot 1 holds 23: evict 23 to slot 4. 34 goes to slot 1. |
| 4 | 45 | 1 | 6 | Slot 1 holds 34: evict 34 to slot 5. 45 goes to slot 1. |

Final state: slot 1 = 45, slot 3 = 12, slot 4 = 23, slot 5 = 34.
Every key sits in one of its two homes, and each lookup still costs
at most two probes. Four keys that all hash to slot 1 under `h1`
were absorbed by a chain of single evictions — no rehash needed.

## Cycles and Rehashing

A displacement walk can loop: key A evicts key B, B evicts C, and C
evicts A again. No sequence of moves can place them all, because the
keys involved form a closed cycle in the "cuckoo graph" whose vertices
are slots and whose edges are keys connecting their two homes. When
that happens the only fix is to **rehash with new hash functions**
(or grow the table), which redraws the graph and almost always breaks
the cycle. Rehashing is rare — with a load factor below 0.5 it
happens with probability well under 1% per insertion — and its cost
is amortized over all the cheap insertions.

```csharp
bool Insert(int key)
{
    for (int steps = 0; steps < MaxSteps; steps++)
    {
        int slot = h1(key);
        if (table[slot] == Empty) { table[slot] = key; return true; }
        (key, table[slot]) = (table[slot], key); // evict, keep walking with the evicted key

        slot = h2(key);
        if (table[slot] == Empty) { table[slot] = key; return true; }
        (key, table[slot]) = (table[slot], key);
    }
    Rehash();          // cycle detected: new hash functions, re-insert everything
    return Insert(key);
}
```

## Load Factor: Keep It Below 0.5

Cuckoo hashing needs slack. At load factor `α = n / m`:

- `α < 0.5`: insertion succeeds quickly with high probability; the
  cuckoo graph is a forest of small trees, so displacement walks are
  short.
- `α` approaching 0.5: cycles appear and rehashes get frequent.
- `α > 0.5`: the cuckoo graph almost surely contains a component
  with more edges than vertices, which *cannot* be placed — insertion
  fails no matter how many times you rehash with the same table size.

So a cuckoo table is sized at least twice the number of keys it will
hold, and it grows (doubles) once the load factor crosses 0.5. The
wasted space buys the worst-case O(1) lookup.

## Deletion and Lookup

Lookup is two probes:

```csharp
bool Contains(int key) => table[h1(key)] == key || table[h2(key)] == key;
```

Deletion is just clearing the slot — there is no tombstone problem,
because nothing ever probes *past* a key the way linear probing
does. Each key's location depends only on its own two hash values,
never on the keys inserted before it.

## When to Use It

- Lookup-heavy tables where worst-case latency matters more than
  memory (routers, caches, in-memory indexes).
- Anywhere a hash-table DoS attack via crafted collisions is a
  concern: worst-case lookups stay O(1) even for adversarial keys.
- Small, fixed-size tables such as hardware caches and Bloom-filter
  cousins (cuckoo filters use the same idea for membership tests).

## Trade-Offs

- Insertion is slower and more complex than chaining or linear
  probing, and it occasionally triggers a full rehash.
- Memory use is at least 2x the key count — a table at load 0.5 is
  half empty by design.
- Two hash functions must be genuinely independent; a bad pair
  collapses the scheme to a single-home table.

## Key Takeaways

- Every key has exactly two homes (`h1`, `h2`), so lookup is O(1)
  worst case — at most two probes, ever.
- Insertion evicts occupants along a displacement walk; a cycle
  means rehash with fresh hash functions.
- Worked example: keys 12, 23, 34, 45 all hit slot 1 under `h1`
  but land at slots 3, 4, 5 and 1 after evictions — slot 1 = 45,
  slot 3 = 12, slot 4 = 23, slot 5 = 34.
- Keep the load factor below 0.5; above it, some key sets are
  unplaceable and insertion fails regardless of rehashing.
- Deletion needs no tombstones — a key's slot depends only on its
  own hashes, never on insertion order.
