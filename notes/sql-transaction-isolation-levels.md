# SQL Transaction Isolation Levels

An isolation level is a contract: how much of other transactions' unfinished work may your transaction see, and how much locking are you willing to pay for? Every level is a trade-off between correctness and concurrency.

## The Three Read Phenomena

| Phenomenon | What happens |
|---|---|
| Dirty read | Reading a row another transaction changed but has not committed (and may roll back) |
| Non-repeatable read | Reading the same row twice in one transaction and getting different committed values |
| Phantom read | Running the same range query twice and getting a different set of rows (a row was inserted/deleted in between) |

## The Levels

| Level | Dirty | Non-repeatable | Phantom | How it works |
|---|---|---|---|---|
| Read Uncommitted | Yes | Yes | Yes | No shared locks; reads whatever is on the page |
| Read Committed | No | Yes | Yes | Shared lock held only while reading each row (SQL Server default) |
| Repeatable Read | No | No | Yes | Shared locks held until transaction end |
| Serializable | No | No | No | Range locks held until transaction end |
| Snapshot | No | No | No | Reads a committed version from `tempdb` (row versioning) |

```sql
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRANSACTION;
-- work here runs at Serializable
COMMIT;
```

The level is set per session/transaction, not per database (except the snapshot-enabling options below). It applies to the next transaction started in that session.

## Locking Behaviour per Level

- **Read Uncommitted** takes no shared locks and ignores exclusive locks — the fastest, and the only level that can return data that never existed (a rolled-back write). Use it only for rough aggregates where a wrong number is harmless.
- **Read Committed** takes a shared lock per row and releases it as soon as the row is read. Two reads of the same row in one transaction can disagree, because the lock is gone between them.
- **Repeatable Read** holds shared locks on every row it read until commit, so no other transaction can modify those rows. It does not lock the *range*, so new rows matching the predicate can still appear — phantoms.
- **Serializable** adds key-range locks, so nobody can insert a row into the range you queried. Deadlocks become much more likely, because two transactions locking overlapping ranges block each other.
- **Snapshot** takes no shared locks at all. Every read sees the last committed version as of transaction start, stored in `tempdb` via row versions.

## Snapshot Isolation and Row Versioning

Snapshot isolation must be enabled on the database first, and it has a cost: every update keeps the old row version in `tempdb` until no transaction needs it.

```sql
ALTER DATABASE Shop SET ALLOW_SNAPSHOT_ISOLATION ON;      -- enables SNAPSHOT level
ALTER DATABASE Shop SET READ_COMMITTED_SNAPSHOT ON;        -- makes Read Committed use versions
```

With `READ_COMMITTED_SNAPSHOT ON`, the default Read Committed level stops blocking readers behind writers — readers see the last committed version instead of waiting. The classic writer-writer conflict remains: two transactions updating the same row still block, and under `SNAPSHOT` level the second one to commit gets error 3960 ("Snapshot isolation transaction aborted due to update conflict") and must retry.

## Worked Example: Two Transactions

Transaction A reads a product's stock (10). Transaction B updates it to 8 and commits. Transaction A reads it again.

- Read Committed: A sees 10, then 8 — non-repeatable read.
- Repeatable Read: A sees 10 both times; B's update blocks until A commits.
- Snapshot: A sees 10 both times; B commits immediately, no blocking.
- Serializable: A sees 10 both times, and B cannot even insert a new product in the queried range until A commits.

## Choosing a Level

- **Read Committed** (default): the right choice for most application code. Add `READ_COMMITTED_SNAPSHOT` when readers blocking behind writers becomes a real problem.
- **Repeatable Read**: when one transaction must read the same rows twice and act on consistent values (for example, check balance then debit).
- **Serializable**: when correctness depends on the *set* of rows, not just individual rows — for example, "insert this booking only if no overlapping booking exists". Keep the transaction short.
- **Snapshot**: long-running reports and read-heavy workloads that must see a consistent point-in-time view without blocking writers.
- **Read Uncommitted**: almost never in application code. If you reach for `NOLOCK`, write down why a wrong answer is acceptable.

## Key Takeaways

- Each level trades correctness for concurrency: higher isolation means more locking and more deadlocks.
- Read Committed is the default and allows non-repeatable and phantom reads; Repeatable Read fixes the first, Serializable fixes both.
- Snapshot isolation gives a consistent point-in-time view with no shared locks, at the cost of `tempdb` row versions and update-conflict errors.
- Enable snapshot behaviour with `ALLOW_SNAPSHOT_ISOLATION` / `READ_COMMITTED_SNAPSHOT` at the database level.
- Pick the weakest level that is still correct for the operation, and keep high-isolation transactions short.
