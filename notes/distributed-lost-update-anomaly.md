# Lost Update Anomaly

A lost update happens when two concurrent transactions read the same value, compute a new value from it, and write back, so the second write silently overwrites the first. One update simply disappears, with no error raised. It is the most common concurrency bug in read-modify-write application code.

## How It Works

- Transaction T1 reads a counter or balance, say 100.
- Transaction T2 reads the same value, 100, before T1 commits.
- T1 computes its new value from 100 and writes it back.
- T2 computes its new value from the stale 100 and writes it back, overwriting T1.
- The final value reflects only one of the two updates.
- Fixes: atomic updates in SQL (`SET balance = balance + 50`), row locks with `SELECT ... FOR UPDATE`, optimistic concurrency with a version column, or serializable isolation.
- The bug needs no exotic setup; two overlapping web requests are enough.

## Worked Example

An account balance starts at 100. T1 deposits 50 and T2 deposits 30, concurrently.

- Both transactions read balance = 100.
- T1 computes `100 + 50 = 150` and writes 150.
- T2 computes `100 + 30 = 130` from its stale read and writes 130.
- Final balance is 130 if T2 writes last, or 150 if T1 writes last.
- The correct result is `100 + 50 + 30 = 180`.
- So either 50 or 30 of deposited money has vanished, depending on write order, and neither transaction saw an error.

With an atomic increment, the database applies both deposits to the current value and reaches 180.

## Code Sketch

```csharp
// Atomic update: no read-modify-write window in application code.
await db.Database.ExecuteSqlInterpolatedAsync(
    $"UPDATE Accounts SET Balance = Balance + {amount} WHERE Id = {id}");

// Or optimistic concurrency with a row version:
// UPDATE Accounts SET Balance = @new, Version = Version + 1
// WHERE Id = @id AND Version = @expected;  -- 0 rows affected means retry
```

- Read-modify-write in application code is unsafe whenever requests can overlap.
- Optimistic concurrency detects the clash but needs retry logic to recover.
- Counters, stock levels and balances are the usual victims; audit them first.

## Key Takeaways

- Lost update: two writers, one stale read each, one update silently gone.
- Prefer atomic SQL increments so the database serializes the arithmetic.
- If you must read then write, use locking or a version check, and handle retries.
