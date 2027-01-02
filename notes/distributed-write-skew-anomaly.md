# Write Skew Anomaly

Write skew happens when two concurrent transactions each read an overlapping set of data, make a decision that is valid on its own, and write to different rows, so together they break an invariant neither would break alone. It is the classic anomaly that snapshot isolation allows and serializable isolation prevents.

## How It Works

- Transaction T1 reads rows A and B, checks an invariant, then updates A.
- Transaction T2 concurrently reads rows A and B, checks the same invariant, then updates B.
- Under snapshot isolation, each transaction sees a consistent snapshot from before the other committed.
- Because they write different rows, there is no write-write conflict for the database to detect.
- Both commit, and the combined result violates the invariant.
- Fixes include serializable isolation, locking the read rows with `SELECT ... FOR UPDATE`, materializing the invariant into one row, or a constraint the database can enforce.
- Predicate locks or serializable snapshot isolation (SSI) detect the dangerous read-write dependency pattern.

## Worked Example

A hospital requires at least 1 doctor on call. Currently 2 doctors, Alice and Bob, are on call.

- T1 (Alice going off call) reads: 2 doctors on call. If she leaves, `2 - 1 = 1` remains, so the invariant holds. She updates her own row to off call.
- T2 (Bob going off call) reads the same snapshot: 2 doctors on call. If he leaves, 1 remains. He updates his own row.
- Neither transaction wrote the other's row, so snapshot isolation lets both commit.
- Final state: `2 - 2 = 0` doctors on call, violating the invariant that at least 1 must remain.
- Had they run serially, the second transaction would have read 1 on call and refused to go off.

Each decision was locally correct; the composition was not.

## Code Sketch

```csharp
// Guard the invariant with a serializable transaction or explicit locks.
await using var tx = await db.Database
    .BeginTransactionAsync(IsolationLevel.Serializable);

int onCall = await db.Doctors.CountAsync(d => d.OnCall);
if (onCall <= 1)
    throw new InvalidOperationException("At least one doctor must stay on call.");

doctor.OnCall = false;
await db.SaveChangesAsync();
await tx.CommitAsync();   // a concurrent twin now aborts or waits
```

- Snapshot isolation feels safe because reads are consistent, yet write skew slips through.
- Application-level checks without locking or serializable isolation are exactly where this bug lives.
- Serializable transactions can abort under contention, so retry logic is required.

## Key Takeaways

- Write skew = overlapping reads, disjoint writes, broken invariant.
- It is allowed by snapshot isolation and prevented by true serializability.
- Whenever code checks a condition then writes based on it, ask what a concurrent twin would do.
