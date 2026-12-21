# Tombstones: Why Deletes Are Writes in LSM and Dynamo-Style Stores

In a B-tree database a delete can find the row and remove it. In an LSM-tree
or Dynamo-style store (Cassandra, DynamoDB internals, RocksDB) data is
spread across immutable files and replicas that may be offline, so a delete
is itself a write: a **tombstone**, a marker record saying "this key was
deleted at timestamp T". The old value is only physically removed later,
during compaction.

## Why you cannot just erase the row

Three facts force the tombstone design:

- **SSTables are immutable.** The old value sits in a file that is never
  edited in place; the newest version of a key wins at read time by
  timestamp comparison across memtable and SSTables.
- **Replicas diverge.** A node that is down during the delete still holds
  the live value. When it rejoins, anti-entropy / read repair must learn
  "deleted" from somewhere — the tombstone is that evidence.
- **Deletes must win ordering.** A delete is just another version. If a
  stale write with an older timestamp arrives late, the tombstone's newer
  timestamp suppresses it.

## The resurrection problem

If a tombstone is purged before every replica has seen it, the deleted
data comes back. Classic timeline:

```text
t=0   Nodes A, B, C all hold user:42 = "Ayesha" (timestamp 100)
t=1   Node C goes offline
t=2   DELETE user:42 at timestamp 200 -> tombstone written to A and B
t=3   Compaction on A and B purges the tombstone (too early!)
t=4   Node C rejoins still holding user:42 = "Ayesha" (timestamp 100)
t=5   Read repair / anti-entropy sees C's value, finds no tombstone
      anywhere, and copies "Ayesha" back to A and B  <- resurrection
```

Nothing in that sequence is a bug in replication; the information that the
key was deleted was destroyed at t=3. Tombstone retention is what prevents
it.

## gc_grace_seconds and purge conditions

Cassandra keeps tombstones for `gc_grace_seconds` (default 864000 =
10 days) before compaction may drop them. The grace period is a bet:
"every replica will be repaired within this window." If a node is down
longer than the grace period and then rejoins unrepaired, resurrection is
possible, which is why operational guidance is to repair at least once per
grace period.

Even after the grace period, compaction can only purge a tombstone when it
can prove no older version survives elsewhere in the compaction set.
RocksDB has the same idea: a deletion marker in the bottommost level can
be dropped only when nothing below it can contain the key. A tombstone in
a non-bottommost level must be kept, because an older SSTable underneath
may still hold the value it shadows.

## Costs of tombstones

- **Read amplification:** a range scan over many deleted rows must step
  over every tombstone; Cassandra warns when a query scans thousands of
  tombstones ("tombstone warning threshold").
- **Storage:** deleted data occupies disk until compaction rewrites the
  files without it.
- **TTL expiry creates tombstones too:** a row expiring via TTL becomes a
  tombstone, so heavy TTL use has the same compaction and scan costs as
  heavy deleting.

## Worked example: when is purge safe?

A table has `gc_grace_seconds = 864000` (10 days). A row is deleted on
day 0. Node C is down from day 1 to day 4, then repaired on day 5, so C
receives the tombstone on day 5.

- Day 3 compaction on A: tombstone age 3 days < 10 days, kept. Correct,
  because C has not seen it yet.
- Day 11 compaction on A: age 11 days > 10 days, and repair already
  delivered it to C on day 5, so purge is safe.

If instead C stayed down until day 12 and was never repaired, the day-11
purge would make resurrection possible when C rejoins — the grace period
was simply shorter than the outage. The fix is operational (repair more
often than the grace period, or raise the grace period), not a code change.

## Read repair interaction

During a quorum read, replicas compare versions; if one returns a live
value and another returns a newer tombstone, the tombstone wins and read
repair writes the tombstone to the stale replica. This is exactly why the
tombstone must still exist at read time: it is the only thing that can
outvote the stale live value.

## Key Takeaways

- In LSM/Dynamo stores a delete writes a tombstone; physical removal
  happens later at compaction.
- Purging a tombstone before all replicas see it causes data resurrection.
- `gc_grace_seconds` (Cassandra default 10 days) bounds how long you may
  leave a node unrepaired.
- Compaction may drop a tombstone only when no older version can exist
  beneath it.
- Tombstones cost read time and disk; heavy deletes/TTLs need compaction
  capacity to match.
