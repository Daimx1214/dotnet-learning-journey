# Quotient Filters

A quotient filter is a probabilistic membership structure, like a Bloom filter,
that answers "is this key probably in the set?" with no false negatives and a
small false-positive rate. Unlike a Bloom filter it supports deletion and can be
merged with another quotient filter, which makes it useful in storage engines
that need to skip disk reads for keys that are definitely absent.

## Quotient and Remainder Fingerprints

Hash the key to a fingerprint of, say, `q + r` bits and split it: the top `q`
bits are the quotient, which selects a slot in a table of 2^q slots, and the
remaining `r` bits are the remainder, which is what actually gets stored in the
slot. The quotient is implicit in the slot position, so each entry costs only
`r` bits plus a few metadata bits.

```csharp
// q = 10 quotient bits -> 1024 slots, r = 8 remainder bits
ulong hash = Hash(key);
ulong quotient = hash >> 8;          // top bits choose the slot
byte remainder = (byte)(hash & 0xFF); // low 8 bits are stored
```

For a random non-member key, its remainder must accidentally match a stored
remainder in the right run, which happens with probability roughly 2^-r. With
`r = 8` that is 1/256 = 0.39%, and with `r = 16` it is 1/65536, about 0.0015%,
at the cost of 16 stored bits per entry instead of 8.

## Runs and Clusters

Several keys can share the same quotient, so their remainders are stored
together in a run: a contiguous group of slots, sorted by remainder, starting at
or after the quotient's home slot. When runs for neighbouring quotients overlap
and merge into one contiguous block, that block is a cluster. Three metadata
bits per slot make this navigable: `is_occupied` marks a slot whose quotient
has a run, `is_continuation` marks slots that continue a run, and `is_shifted`
marks remainders pushed away from their home slot by earlier runs.

```text
slot:      5    6    7    8    9
occupied:  1    0    1    0    0
stored:    r5a  r5b  r7a  .    .
           ^run for q=5^ ^q=7
```

Here quotient 5 has two remainders in slots 5 and 6, and quotient 7 has one in
slot 7. A lookup for quotient 5 scans its run and compares remainders; a lookup
for quotient 6 finds `is_occupied` clear and immediately answers "absent".

## Lookup, Insert, and Delete

Lookup computes the quotient and remainder, checks the occupied bit, then walks
to the run and compares remainders. Insert places the remainder into its run in
sorted order, shifting later entries in the cluster one slot right if needed,
which is why inserts get slower as the table fills. Delete removes the remainder
and shifts entries back; this is possible because, unlike Bloom filter bits,
each remainder belongs to exactly one key. Load factor is usually kept at or
below about 0.9, since clusters grow long near full capacity.

## Worked Example: Sizing a Filter

To store up to 1,000,000 keys at load factor 0.9, the table needs at least
1,000,000 / 0.9 = 1,111,112 slots, so choose q = 21, giving 2^21 = 2,097,152
slots, or q = 20 with 1,048,576 slots and a higher load of about 0.95. With
r = 8 remainder bits plus 3 metadata bits, each slot costs 11 bits, so the
q = 21 table is about 2,097,152 x 11 / 8 = 2.88 MB, for a false-positive rate
near 0.39%. Raising r to 16 drops false positives to about 0.0015% but grows
the table to 19 bits per slot, about 4.98 MB.

## Versus Bloom and Cuckoo Filters

A Bloom filter is simpler and slightly more space-efficient for a static set,
but it cannot delete (without counting variants) and cannot enumerate or merge
entries. A cuckoo filter also stores fingerprints and supports deletion, usually
with better space efficiency at low false-positive rates, but its inserts can
fail when displacement loops, and merging two cuckoo filters is awkward. Quotient
filters shine when merging, resizing, or iterating stored fingerprints matters,
at the cost of more complex cluster bookkeeping.

## Common Pitfalls

- Letting the load factor approach 1.0 makes clusters huge and inserts crawl;
  resize before the table is nearly full.
- Using a weak hash function creates correlated quotients and long runs; the
  fingerprint bits must look uniform.
- Forgetting that false positives are expected: a positive answer means "check
  the real store", never "the key definitely exists".
- Storing remainders without the metadata bits makes runs impossible to locate
  once entries have shifted.

## Key Takeaways

- Split the fingerprint: quotient picks the slot, remainder is stored there.
- False-positive rate is roughly 2^-r for r remainder bits.
- Runs group same-quotient remainders; merged runs form clusters tracked by 3 metadata bits.
- Deletion and merging are supported, unlike a plain Bloom filter.
- Keep load factor moderate so clusters stay short and inserts stay fast.
