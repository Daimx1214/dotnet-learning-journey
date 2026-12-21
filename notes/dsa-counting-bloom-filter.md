# Counting Bloom Filters: Adding Deletion to a Bloom Filter

A classic Bloom filter stores one bit per slot, so it can never delete:
clearing a bit might break another element that shares that slot. A
**counting Bloom filter** replaces each bit with a small counter. Insert
increments the `k` counters, delete decrements them, and lookup checks
that all `k` counters are greater than zero.

## Worked example with hand-computed hashes

Use `m = 16` counters and `k = 2` hash functions, defined explicitly so
every number below can be checked by hand:

```text
h1(x) = x mod 16
h2(x) = (5x + 1) mod 16
```

Insert four values:

```text
x=3:   h1=3,  h2=(15+1) mod 16 = 0
x=19:  h1=3,  h2=(95+1) mod 16 = 96 mod 16 = 0    (same slots as 3!)
x=7:   h1=7,  h2=(35+1) mod 16 = 36 mod 16 = 4
x=10:  h1=10, h2=(50+1) mod 16 = 51 mod 16 = 3
```

Counter state (only non-zero slots shown):

```text
counter[0]  = 2   (from 3 and 19)
counter[3]  = 3   (from 3, 19, and 10)
counter[4]  = 1   (from 7)
counter[7]  = 1   (from 7)
counter[10] = 1   (from 10)
```

Lookups:

- `19`: counters 3 and 0 are 3 and 2, both > 0 → "probably present". True.
- `35`: h1 = 3, h2 = (175+1) mod 16 = 176 mod 16 = 0 → counters 3 and 0
  are both > 0 → "probably present", but 35 was never inserted. This is a
  **false positive**, exactly as in a classic Bloom filter.
- `8`: h1 = 8, counter[8] = 0 → "definitely absent". Always trustworthy.

## Deletion, step by step

Delete `3`: decrement counters 3 and 0 → counter[3] = 2, counter[0] = 1.
Lookup `19` still succeeds (2 and 1, both > 0), which is the whole point:
the shared slots survived because the counters remembered `19`.

Delete `19`: decrement again → counter[3] = 1, counter[0] = 0.
Now lookup `3` fails at counter[0] = 0 (correct, it was deleted), and
lookup `10` still succeeds via counters 10 (=1) and 3 (=1). 

The danger: deleting an element that was **not** inserted (for example the
false positive `35`) decrements real counters and can create false
negatives for genuine members. Only delete values you know were inserted.

## Counter size and overflow

Counters are usually 4 bits (values 0–15), so a counting filter uses about
4x the memory of a classic filter for the same `m`. With a properly sized
filter, the chance of a counter reaching 15 is tiny; implementations
saturate at 15 (stop incrementing) rather than wrap to 0, because wrapping
would instantly create false negatives. A saturated counter can no longer
be decremented safely, which is an accepted, rare degradation.

## Counting vs quotient vs cuckoo filters

| Filter | Delete? | Notes |
| --- | --- | --- |
| Classic Bloom | No | 1 bit/slot, simplest |
| Counting Bloom | Yes | ~4 bits/slot, overflow care needed |
| Quotient filter | Yes | Stores hash quotients; cache-friendly, mergeable |
| Cuckoo filter | Yes | Stores short fingerprints; better space at low error rates |

Counting Bloom filters win on simplicity: same hash machinery as Bloom,
just wider slots. If memory is tight and deletions are needed, cuckoo or
quotient filters usually give a lower false-positive rate per byte.

## Key Takeaways

- Counting Bloom filters replace bits with counters, enabling deletion by
  decrementing.
- Lookup is unchanged: all `k` counters > 0 means "probably present",
  any zero means "definitely absent".
- Never delete an element that was not inserted; a false-positive delete
  corrupts other members.
- 4-bit counters are standard; saturate on overflow, never wrap.
