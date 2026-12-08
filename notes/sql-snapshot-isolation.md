# Snapshot Isolation in SQL Server

Under the default `READ COMMITTED` isolation level, readers take
shared locks and can be blocked by writers, and a long-running
read can see different data at different points in the query.
**Snapshot isolation** removes both problems: a transaction reads
from a consistent snapshot of the database as it was when the
transaction started, without taking shared locks, so readers
never block writers and writers never block readers.

## Row Versioning and tempdb

Snapshot isolation is built on **row versioning**. When it is
enabled, every update or delete writes the previous version of
the row into the **version store** in `tempdb`, and the row gets
a 14-byte versioning tag (transaction sequence number plus a
pointer to the previous version). A snapshot transaction follows
these pointers to reconstruct each row as of its start time.

Enable it at the database level, then request it per transaction:

```sql
ALTER DATABASE ShopDB SET ALLOW_SNAPSHOT_ISOLATION ON;
GO

SET TRANSACTION ISOLATION LEVEL SNAPSHOT;
BEGIN TRANSACTION;

-- Sees ShopDB exactly as it was when the transaction began,
-- even if other sessions commit changes meanwhile.
SELECT ProductId, Stock FROM Products WHERE ProductId = 42;

COMMIT TRANSACTION;
```

Costs to budget for: `tempdb` must have room for the version
store (long-running snapshot transactions hold versions alive
and can grow it), every versioned row is 14 bytes larger, and
update/delete throughput drops slightly because each write
copies the old row.

## Update Conflicts: Error 3960

Snapshot isolation is optimistic about **writes**: two
transactions can both read the same row, but if both try to
update it, the second one to commit loses. SQL Server detects
that the row changed after the snapshot transaction's start and
aborts it with:

```text
Msg 3960, Level 16, State 1
Snapshot isolation transaction aborted due to update conflict.
```

Concretely: transaction A and transaction B both start, both
read `Stock = 10` for product 42. A updates it to 9 and commits.
B then tries to update it to 8 and gets error 3960 — B must
retry from the beginning. Under `READ COMMITTED`, B would simply
have blocked until A committed and then overwritten the row
(last writer wins, no error). Application code using snapshot
isolation must therefore handle 3960 with a retry loop, exactly
like a deadlock retry.

## Snapshot vs Read Committed Snapshot

SQL Server offers a second, related mode: **read committed
snapshot isolation (RCSI)**, enabled with
`ALTER DATABASE ... SET READ_COMMITTED_SNAPSHOT ON`. It changes
the meaning of the existing `READ COMMITTED` level instead of
requiring a new level:

| | Snapshot isolation | Read committed snapshot (RCSI) |
|---|---|---|
| Enabled by | `ALLOW_SNAPSHOT_ISOLATION ON` | `READ_COMMITTED_SNAPSHOT ON` |
| Snapshot scope | Whole transaction | Single statement |
| Consistent multi-statement reads | Yes | No — each statement sees the latest committed data |
| Update conflict error 3960 | Yes | No — last writer wins |
| Code change needed | `SET TRANSACTION ISOLATION LEVEL SNAPSHOT` | None — existing `READ COMMITTED` code just behaves differently |

## When to Use It

- **Snapshot isolation**: reporting or multi-statement logic
  that must see one consistent view of the data (e.g. read a
  total, then read the line items that make it up, and have the
  two agree), with a low rate of write-write contention on the
  same rows.
- **RCSI**: the low-friction default for reducing blocking in
  OLTP workloads — turn it on and existing code keeps working,
  with readers no longer waiting on writers.
- Avoid snapshot isolation on hot rows updated by many
  concurrent transactions: error 3960 retries will dominate.
  A classic bad fit is a single counter row (e.g. a global
  sequence number stored in a table) updated by every
  transaction.

## Trade-Offs

- `tempdb` pressure: version-store growth is proportional to
  update volume times the lifetime of the oldest open snapshot
  transaction. Monitor `sys.dm_tran_version_store_space_usage`
  and the version-store size in `tempdb`.
- Readers see stale data by design — a snapshot transaction
  never sees commits made after it started, even its own
  session's other transactions.
- Enabling either mode requires a single-user-style
  configuration change (`ALTER DATABASE ... SET ...`) that
  waits for exclusive database access; plan it for a
  maintenance window on a busy database.

## Key Takeaways

- Snapshot isolation gives each transaction a consistent view
  of the database as of its start, using row versions stored
  in `tempdb`; readers never block writers.
- Enabling it costs 14 bytes per versioned row plus version
  store space in `tempdb`, and long-running transactions hold
  versions alive.
- If two snapshot transactions update the same row, the second
  committer gets error 3960 and must retry.
- RCSI is statement-level, needs no code change, and has no
  update-conflict error — use it to cut blocking in OLTP, and
  reserve full snapshot isolation for multi-statement
  consistency requirements.
- Snapshot isolation is a poor fit for hot rows with heavy
  concurrent writes; expect 3960 retries there.
