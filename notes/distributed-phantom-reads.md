# Phantom Reads

A phantom read occurs when a transaction runs the same predicate query twice and the second run returns rows that were not there the first time, inserted by a concurrent transaction. The "phantom" is a new row matching the condition, as opposed to a changed value in an existing row. It matters for any logic that counts, sums, or checks existence before inserting.

## How It Works

- Transaction T1 queries rows matching a predicate, for example employees with salary above 50,000.
- Transaction T2 inserts a new row matching that predicate and commits.
- T1 repeats the query and now sees an extra row: the phantom.
- Row-level locks cannot prevent this, because the new row did not exist to be locked.
- Prevention needs predicate or range locks, as in serializable locking, or snapshot-based detection such as SSI.
- Under snapshot isolation, T1 keeps reading its original snapshot, so phantoms are not observed within the transaction.
- The SQL standard's isolation levels historically allowed phantoms at repeatable read, though real databases differ.

## Worked Example

Employees earning over 50,000 initially have salaries 55,000, 60,000 and 70,000.

- T1 counts them: 3 employees, with total salary `55,000 + 60,000 + 70,000 = 185,000`.
- T1 plans a bonus pool based on that count of 3.
- Meanwhile T2 hires a new employee at 60,000 and commits.
- T1 repeats the same query: now 4 employees, total `185,000 + 60,000 = 245,000`.
- The fourth employee is the phantom: no existing row changed, yet the result set grew.
- If T1 had already approved a fixed pool for 3 people, the budget logic is now wrong.

The same pattern breaks "insert only if no booking exists for this slot" checks.

## Code Sketch

```csharp
// Serializable isolation makes the predicate stable for the transaction.
await using var tx = await db.Database
    .BeginTransactionAsync(IsolationLevel.Serializable);

int count = await db.Employees.CountAsync(e => e.Salary > 50_000);
// ... decide based on count, then write ...
await db.SaveChangesAsync();
await tx.CommitAsync();

// Alternative: a unique constraint on the slot being claimed,
// letting the database reject the second insert outright.
```

- Checking existence then inserting, without a constraint, is a phantom waiting to happen.
- Snapshot isolation hides phantoms during reads but can still allow write skew on commit.
- Serializable range locks can reduce concurrency, so keep such transactions short.

## Key Takeaways

- A phantom is a newly appearing row that matches your predicate, not a modified row.
- Row locks alone cannot stop phantoms; predicate-level protection is required.
- Prefer unique constraints for existence rules, and serializable isolation for count-based logic.
