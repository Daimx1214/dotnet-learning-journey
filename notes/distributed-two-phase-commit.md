# Two-Phase Commit and Its Trade-Offs

Two-phase commit (2PC) is the classic protocol for making a transaction atomic across multiple databases or services: either every participant commits, or none does. It achieves that guarantee, but at the cost of blocking when the coordinator fails at the wrong moment.

## The Two Phases

A coordinator drives the transaction; participants hold the data.

1. **Prepare phase:** the coordinator asks each participant "can you commit?" Each participant writes the changes to a durable log, locks the affected rows, and votes Yes or No. A Yes vote is a promise: "I can commit whenever you tell me to."
2. **Commit phase:** if all voted Yes, the coordinator records the decision durably and tells everyone to commit. If anyone voted No (or timed out), it tells everyone to abort and release locks.

```csharp
// Simplified coordinator logic
public async Task<bool> RunTwoPhaseCommitAsync(
    IReadOnlyList<IParticipant> participants, string txId)
{
    // Phase 1: prepare
    foreach (var p in participants)
    {
        if (!await p.PrepareAsync(txId)) // any No -> abort everywhere
        {
            foreach (var q in participants) await q.AbortAsync(txId);
            return false;
        }
    }

    // Decision is durable before anyone is told
    await LogDecisionAsync(txId, commit: true);

    // Phase 2: commit (retried until every participant acknowledges)
    foreach (var p in participants) await p.CommitAsync(txId);
    return true;
}
```

## The Blocking Problem

If the coordinator crashes after participants voted Yes but before sending the decision, participants are stuck in-doubt: they hold locks and cannot commit or abort on their own, because either choice might contradict the coordinator's recorded decision. They must wait for the coordinator to recover and ask it what was decided.

This is why 2PC is called a blocking protocol, and why it hurts availability: one dead coordinator can freeze rows across every participating database.

## Worked Example: Latency Cost

Suppose a transaction touches 3 databases, each prepare takes 4 ms of network round trip plus 2 ms to fsync the prepare record, and commit is the same again.

- Prepare phase (parallel): max over participants = 4 + 2 = 6 ms.
- Coordinator logs decision: 2 ms fsync.
- Commit phase (parallel): 6 ms.
- Total added latency ≈ 14 ms, and locks are held for roughly the whole 14 ms.

Compare that with a single-database commit at ~6 ms: 2PC more than doubles latency here, and lock hold time grows with the slowest participant, which raises contention and deadlock risk under load.

## When to Use It — and Alternatives

- **Use 2PC** inside one trust boundary where participants support XA-style prepare (e.g. some database-to-database transactions) and correctness matters more than availability.
- **Sagas** trade atomicity for availability: a sequence of local transactions, each with a compensating action to undo it. There is no global lock, but intermediate states are visible.
- **Outbox + idempotent consumers** avoid distributed transactions entirely for the common "update DB and publish event" case: write the event in the same local transaction, then relay it at-least-once.

Three-phase commit (3PC) removes blocking in theory, but assumes bounded message delays, so real systems rarely use it over unreliable networks.

## Key Takeaways

- 2PC gives atomicity across participants: all commit or all abort.
- A Yes vote is a durable promise; after voting Yes a participant cannot decide alone.
- Coordinator failure mid-protocol blocks participants holding locks — the core availability cost.
- For cross-service workflows, sagas or the transactional outbox usually fit better.
