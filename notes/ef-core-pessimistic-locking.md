# Pessimistic Locking with EF Core

Optimistic concurrency (a rowversion check) assumes conflicts are rare and retries when they happen. Pessimistic locking takes the opposite bet: lock the row up front so nobody else can change it while you work. EF Core has no built-in pessimistic-lock API, so you express the lock in SQL and let EF track the returned entities.

## Locking Hints in SQL Server

`SELECT ... WITH (UPDLOCK, ROWLOCK)` takes an update lock on the rows read. Other transactions can still read them (shared locks are compatible with update locks), but a second `UPDLOCK` on the same row blocks, and writers block too. Add `HOLDLOCK` (serializable) when you also need to prevent phantom inserts into a range.

The lock is held until the transaction commits or rolls back, so pessimistic locking only makes sense inside an explicit transaction — and that transaction should be as short as possible.

## Doing It with EF Core

Use `FromSqlInterpolated` so parameters stay parameterized, and wrap the read-modify-write in a transaction:

```csharp
await using var tx = await db.Database.BeginTransactionAsync();

var account = await db.Accounts
    .FromSqlInterpolated(
        $"SELECT * FROM Accounts WITH (UPDLOCK, ROWLOCK) WHERE Id = {accountId}")
    .SingleAsync();

if (account.Balance < amount)
    throw new InvalidOperationException("Insufficient funds.");

account.Balance -= amount;
await db.SaveChangesAsync();
await tx.CommitAsync(); // lock released here
```

Because the entity is tracked, `SaveChangesAsync` issues a normal `UPDATE`; the `UPDLOCK` guarantees no concurrent transaction changed the balance between our read and write.

## Worked Example: Why It Matters

Account balance is 100. Two requests each try to withdraw 80 at the same time.

- **Without locking:** both read 100, both pass the check, both write 20. Total withdrawn is 160 from a 100 balance — a lost update.
- **With UPDLOCK:** request 1 locks the row, reads 100, writes 20, commits. Request 2 blocks on its `SELECT`, then reads 20, fails the check, and is rejected. Exactly one withdrawal succeeds.

The cost is waiting: if request 1 holds the lock for 200 ms, request 2 waits 200 ms. Lock waits show up in SQL Server as `LCK_M_U` wait types, and long lock chains are a common cause of timeouts.

## Deadlocks and Lock Ordering

Pessimistic locking invites deadlocks when two transactions lock rows in opposite orders (tx1 locks A then wants B; tx2 locks B then wants A). SQL Server picks a victim and rolls it back with error 1205. Defenses:

- Always lock rows in a consistent order, e.g. ascending primary key.
- Keep transactions short; never wait for user input while holding a lock.
- Catch error 1205 and retry the whole transaction a few times with backoff.

For PostgreSQL the equivalent is `SELECT ... FOR UPDATE`, and `FOR UPDATE SKIP LOCKED` is the standard trick for job queues where workers should skip rows others already claimed.

## Controlling How Long You Wait

By default a blocked `SELECT ... WITH (UPDLOCK)` waits forever (until the command timeout). For user-facing requests it is often better to fail fast and let the caller retry or show a "busy" message. SQL Server exposes this per session with `SET LOCK_TIMEOUT`, and the `NOWAIT` hint fails immediately:

```csharp
// Fail with error 1222 instead of waiting more than 2 seconds
await db.Database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT 2000;");
```

Error 1222 ("Lock request time out period exceeded") is then caught and turned into a retry or a friendly conflict response. Note that `SET LOCK_TIMEOUT` is session-scoped, so it must run on the same connection as the locking query — another reason to keep the whole unit of work inside one explicit transaction on one context.

Choose pessimistic locking when conflicts are frequent and the critical section is short (seat booking, balance updates, queue claiming). Choose optimistic concurrency when conflicts are rare and think-time is long (editing a profile form), because holding a database lock across user think-time blocks everyone else.

## Key Takeaways

- EF Core has no pessimistic-lock API; use `FromSqlInterpolated` with `UPDLOCK` (SQL Server) or `FOR UPDATE` (PostgreSQL).
- The lock lives until commit/rollback, so always pair it with an explicit, short transaction.
- It prevents lost updates when conflicts are likely, at the cost of blocking other transactions.
- Lock rows in a consistent order and retry on deadlock error 1205.
