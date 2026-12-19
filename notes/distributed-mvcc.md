# Multi-Version Concurrency Control (MVCC)

Multi-version concurrency control lets readers and writers work at
the same time without blocking each other. Instead of overwriting a
row in place, an update creates a new version of the row, and each
transaction reads the version that was current when its snapshot was
taken. PostgreSQL, Oracle, MySQL/InnoDB, and SQL Server's snapshot
isolation are all built on this idea.

## Row Versions and Visibility

In PostgreSQL every row version carries two transaction ids:

- `xmin` — the transaction that created this version.
- `xmax` — the transaction that deleted or replaced it (0 if none).

A transaction with snapshot taken at some point sees a version only
if `xmin` committed before the snapshot and `xmax` is either empty,
still in progress, or committed after the snapshot. An update is
really a delete plus an insert: the old version gets its `xmax`
stamped, and a new version is written with the updater's id as
`xmin`. The old version stays on disk for any older snapshot that
still needs it.

```sql
-- PostgreSQL exposes the version metadata as system columns
SELECT xmin, xmax, id, balance FROM accounts WHERE id = 1;
```

SQL Server's snapshot isolation works similarly but stores old
versions in a version store in `tempdb`, leaving a 14-byte pointer
in the current row instead of keeping dead versions in the table.

## Snapshot Reads Without Blocking Writers

Because readers pick a version instead of taking a shared lock,
a long reporting query never blocks an update, and an update never
blocks the report. Each transaction gets a consistent view: under
repeatable read / snapshot isolation, re-running the same query
returns the same rows even while other transactions commit changes.

The trade-off is storage and cleanup. Every update leaves a dead
version behind, so tables bloat if old versions are not reclaimed.

## Garbage Collection: Vacuum

PostgreSQL's `VACUUM` (usually autovacuum) removes row versions that
no running transaction can still see — those whose `xmax` committed
before the oldest active snapshot. A single long-running transaction
pins the horizon and stops vacuum from reclaiming anything newer
than its snapshot, which is a classic cause of table bloat.

```sql
-- Dead tuples waiting for vacuum, per table
SELECT relname, n_dead_tup, last_autovacuum
FROM pg_stat_user_tables
ORDER BY n_dead_tup DESC;
```

SQL Server instead cleans its tempdb version store in the
background; long snapshot transactions there show up as version
store growth and tempdb pressure.

## Write-Write Conflicts

MVCC removes read-write blocking, not write-write conflicts. If two
concurrent transactions update the same row, the first to commit
wins. In PostgreSQL under repeatable read, the second gets a
serialization error (`could not serialize access due to concurrent
update`, SQLSTATE 40001) and must retry. SQL Server snapshot
isolation raises an update conflict error (3960) for the same
situation. Applications using snapshot-style isolation therefore
need retry logic around transactions that write.

There is a subtler limit too: snapshot isolation alone still allows
write skew, where two transactions read overlapping data, write
disjoint rows, and together break an invariant. PostgreSQL's
serializable level adds predicate locks (SSI) on top of MVCC to
detect and abort those cases.

## Key Takeaways

- MVCC keeps multiple versions of each row; `xmin`/`xmax`-style
  metadata decides which version a snapshot can see.
- Readers never block writers and writers never block readers,
  which is why snapshot reads scale well for reporting workloads.
- Dead versions must be garbage-collected (PostgreSQL vacuum,
  SQL Server's tempdb version store); long transactions delay this
  and cause bloat.
- Concurrent updates to the same row still conflict — one commits,
  the other must retry — and snapshot isolation alone permits
  write skew.
