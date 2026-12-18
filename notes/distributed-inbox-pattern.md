# Inbox Pattern (Consumer-Side Deduplication)

Message brokers deliver at-least-once: the same message can arrive twice
after a redelivery, a rebalance, or a consumer crash before acknowledgement.
The inbox pattern makes the consumer safe against duplicates by recording
every processed message ID in a table, in the *same database transaction* as
the business write it causes.

## How It Works

1. A message arrives with a unique ID (assigned by the producer).
2. The consumer opens a transaction and inserts the message ID into an
   `inbox` table where the ID is the primary key.
3. If the insert succeeds, this is the first delivery: apply the business
   change in the same transaction and commit both together.
4. If the insert fails with a primary-key violation, the message was already
   processed: roll back, skip the business logic, and acknowledge the message.

```sql
CREATE TABLE inbox (
    message_id   UUID PRIMARY KEY,
    processed_at TIMESTAMPTZ NOT NULL DEFAULT now()
);
```

```csharp
await using var tx = await db.Database.BeginTransactionAsync(ct);
try
{
    db.Inbox.Add(new InboxEntry { MessageId = message.Id });
    await db.SaveChangesAsync(ct);          // throws on duplicate ID

    // business write, same transaction
    db.Orders.Add(new Order { /* from message */ });
    await db.SaveChangesAsync(ct);

    await tx.CommitAsync(ct);
}
catch (DbUpdateException)
{
    // duplicate delivery — already processed, just ack
    await tx.RollbackAsync(ct);
}
```

The atomicity is the whole point. If recording the ID and applying the change
were separate steps, a crash between them would either lose the dedup record
(duplicate applied later) or lose the change (message marked done but never
applied).

## Inbox vs Outbox

They are mirror images and are often used together:

| | Outbox | Inbox |
|---|---|---|
| Side | Producer | Consumer |
| Problem solved | Publish reliably with the DB write | Process each message once |
| Mechanism | Write event row in same tx, relay publishes it | Insert message ID in same tx as handling |

Outbox guarantees the event is sent at least once; inbox guarantees it is
*applied* at most once. Together they give effectively-once processing.

## Practical Details

- **Message IDs must be stable.** The producer assigns the ID once; retries
  and redeliveries must reuse it, or dedup cannot recognise the duplicate.
- **Cleanup/retention.** The inbox grows forever unless pruned. Delete rows
  older than the broker's maximum redelivery window (often days to a few
  weeks) with a periodic job — after that, a duplicate can no longer arrive.
- **Scope.** If one consumer handles many message types, either use one inbox
  table for all or key it by `(consumer_name, message_id)` when several
  logical consumers share a database.
- The pattern needs the business write to be in the same database. If
  handling calls an external API instead, dedup needs an idempotency key on
  that API, or the inbox insert must happen first and the external call made
  safe to repeat.

## Key Takeaways

- Record processed message IDs in an inbox table, primary key = message ID.
- Insert the ID and apply the business change in one transaction — atomicity
  is what makes it correct.
- A primary-key violation means "already processed": skip and acknowledge.
- Prune old inbox rows beyond the broker's redelivery window.
