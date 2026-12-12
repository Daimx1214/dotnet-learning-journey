# Robin Hood Hashing

Robin Hood hashing is an open-addressing hash table scheme built
on linear probing, with one twist: when inserting, if the new key
has travelled farther from its home slot than the key currently
occupying a slot, they swap — the "rich" key (close to home) gives
up its slot to the "poor" key (far from home). This keeps probe
lengths nearly uniform instead of letting a few keys end up very
far from home.

## Displacement and Probe Sequence Length

Each stored key has a displacement: how many slots past its home
slot it sits. The probe sequence length (PSL) of a lookup is
displacement + 1. Plain linear probing lets displacements vary
wildly, so worst-case lookups are slow even when the average is
fine. Robin Hood insertion maintains the invariant that along any
probe run, displacements stay as balanced as possible, which
sharply reduces the variance and the maximum PSL at a given load
factor.

```text
insert(key):
    i = home(key); d = 0
    loop:
        if slot i is empty: store key with displacement d; done
        if displacement[i] < d:
            swap(key, slot[i]); swap(d, displacement[i])
        i = (i + 1) mod m; d = d + 1
```

## Worked Insert Trace

Table size m = 10, home slot = key mod 10. Insert 12, 23, 32, 42:

- 12 goes to slot 2, displacement 0.
- 23 goes to slot 3, displacement 0.
- 32 (home 2): slot 2 holds 12 with displacement 0, not less than
  the incoming 0, so probe on. Slot 3 holds 23 with displacement
  0, but the incoming key has now travelled 1 — swap. 32 takes
  slot 3 with displacement 1, and the evicted 23 continues to the
  empty slot 4 with displacement 1.
- 42 (home 2): slot 2 (12, d=0) and slot 3 (32, d=1) are not
  poorer than the incoming key at those points (d=0, then d=1),
  but slot 4 holds 23 with d=1 while 42 has travelled 2 — swap.
  42 takes slot 4 with displacement 2; 23 moves to slot 5 with
  displacement 2.

```text
slot:   2     3     4     5
key:    12    32    42    23
disp:   0     1     2     2
```

Lookup benefits twice. Finding 23 probes slots 3, 4, 5 — three
probes, PSL 3. Searching for absent 52 (home 2) can stop early:
slots 2, 3, 4 hold displacements 0, 1, 2 matching the search's own
travel distance, but at slot 5 the occupant's displacement (2) is
less than the distance travelled (3). If 52 were present it would
have displaced that key during insertion, so it is absent — no
need to probe on to an empty slot.

## Deletion by Backward Shift

Deletion needs no tombstones. Remove the key, then shift each
following key one slot back while its displacement is greater
than 0, decrementing displacements, until an empty slot or a key
already home (displacement 0) is reached. Deleting 32 from the
table above: 42 shifts from slot 4 to slot 3 (displacement 2 → 1),
23 shifts from slot 5 to slot 4 (2 → 1), and slot 5 becomes empty.
Every remaining key is still reachable by probing from its home.

## Pitfalls and When to Use

- The early-exit lookup only works if insertion maintains the
  invariant; mixing in tombstone deletion breaks it — use backward
  shift.
- Load factor still matters: as the table approaches full, probe
  lengths grow for every open-addressing scheme. Resize around
  0.85–0.9 load.
- Clustering is reduced, not eliminated; a weak hash function
  still produces long runs.
- It suits cache-friendly in-memory tables (one flat array, no
  per-entry allocations), which is why variants appear in
  high-performance hash map libraries.

## Key Takeaways

- Robin Hood hashing is linear probing plus displacement-based
  swapping during insertion.
- It equalises probe sequence lengths, cutting worst-case lookups.
- Lookup can stop early when the occupant's displacement is less
  than the distance travelled.
- Backward-shift deletion avoids tombstones and preserves the
  invariant.
- Keep the load factor moderate and the hash function decent.
