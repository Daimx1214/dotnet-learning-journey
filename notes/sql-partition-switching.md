# SQL Partition Switching and the Sliding Window

Deleting a year of old rows from a huge table is slow, logs heavily, and
blocks other work. Partition switching avoids all of that: if the table
is partitioned by date, an entire partition can be moved in or out with
a metadata-only operation that completes almost instantly, regardless
of how many rows it holds.

## What SWITCH does

```sql
ALTER TABLE dbo.Orders
SWITCH PARTITION 3 TO dbo.OrdersArchive PARTITION 3;
```

This moves partition 3 of `Orders` into partition 3 of
`OrdersArchive`. No rows are copied; the storage engine just reassigns
the partition's pages to the other table in the catalog. A partition
with a hundred million rows switches as fast as an empty one. The
source partition is left empty, ready to receive new data.

The reverse direction loads data just as fast: load and index a staging
table at leisure, then switch it into the main table as a new partition,
making the data visible atomically.

## Requirements for a switch

Switching is strict, because it is only a metadata change. The two
partitions must be interchangeable:

- **Same structure**: identical columns, types, and nullability.
- **Aligned indexes**: every index on the source partition must have a
  matching index on the target, partitioned the same way. A single
  non-aligned index on either table blocks the switch.
- **Check constraints**: the target table needs a `CHECK` constraint
  proving its rows belong to the partition's boundary range (for a
  staging table being switched in), so the engine can trust the data
  without scanning it. Trusted, enabled constraints are required.
- **Same filegroup**: both partitions must live on the same filegroup,
  since pages are not moved.
- **Empty target**: the destination partition must be empty. Switching
  into a partition that already has rows is not allowed (with the
  exception of switching a whole table into an empty partition).
- Foreign keys, triggers, and replication settings add further
  restrictions; check them before designing around switching.

If any requirement is unmet, the `ALTER TABLE` fails with an error
rather than falling back to copying rows.

## The sliding-window archival pattern

The standard use is a rolling retention window, for example keeping 12
monthly partitions online:

1. Create the partition function and scheme with monthly boundaries,
   plus one extra empty partition at each end.
2. Each month, `SWITCH` the oldest partition out to an archive table.
   The archive table can then be queried cheaply, backed up separately,
   or dropped: dropping a switched-out table is also fast, which makes
   "delete last year's data" a near-instant operation.
3. `SPLIT` a new boundary at the top end to create next month's empty
   partition, and `MERGE` the now-empty oldest boundary away.
4. Rebuild or maintain indexes per partition, so maintenance touches
   only the active partition instead of the whole table.

Each step is a small metadata operation, so the monthly job runs in
seconds and generates minimal transaction log compared with a mass
`DELETE`, which logs every row and can escalate locks.

## Locking and schema-modification caution

Switching takes a schema modification (Sch-M) lock on both tables,
briefly but exclusively. On a busy table, acquiring that lock can wait
behind long-running queries, and while it waits, new queries queue
behind it, causing a visible stall. Practical mitigations:

- Run switches in a quiet window, and set a lock timeout so a blocked
  switch fails and retries later instead of queueing traffic.
- Keep transactions that touch the table short around switch time.
- `SPLIT` and `MERGE` of boundaries can move data if the affected
  partition is not empty; always switch data out first, then merge the
  empty boundary, so the operation stays metadata-only.

## Pitfalls

- Forgetting the `CHECK` constraint on the staging/archive table is the
  most common switch failure.
- An index added later without alignment quietly breaks future switches.
- Partitioning a small table adds complexity for no benefit; switching
  pays off at large row counts with a natural date-based lifecycle.

## Key Takeaways

- `SWITCH PARTITION` moves a whole partition by metadata only: instant,
  minimally logged, atomic.
- It demands aligned indexes, matching structure, check constraints,
  the same filegroup, and an empty target.
- The sliding-window pattern (switch out old, split new, merge empty)
  turns archival and deletion of huge data into seconds-long jobs.
