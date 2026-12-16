# Event Sourcing Basics in ASP.NET Core

Event sourcing stores every change as an immutable event instead of overwriting a row with the latest state. The event log is the source of truth, and current state is derived by replaying events in order. It suits domains where history matters, such as orders, payments, and ledgers.

## Events as the Source of Truth

A state-based table answers "what is the balance now?" and forgets how it got there. An event store answers both: `AccountOpened`, `MoneyDeposited(500)`, `MoneyWithdrawn(120)` explains the balance of 380 and can be audited or replayed later. Events are past-tense facts, never updated or deleted; corrections are new compensating events such as `DepositReversed`.

```csharp
public abstract record AccountEvent;
public sealed record AccountOpened(Guid Id, string Owner) : AccountEvent;
public sealed record MoneyDeposited(decimal Amount) : AccountEvent;
public sealed record MoneyWithdrawn(decimal Amount) : AccountEvent;
```

## Aggregates and Applying Events

An aggregate is the consistency boundary: commands are validated against state rebuilt from its own event stream, then new events are appended. Each event has an `Apply` step that folds it into state, so invariants (for example, balance never goes negative) are checked in one place before anything is persisted.

```csharp
public sealed class Account
{
    public decimal Balance { get; private set; }
    public int Version { get; private set; }

    public void Apply(AccountEvent e)
    {
        switch (e)
        {
            case MoneyDeposited d: Balance += d.Amount; break;
            case MoneyWithdrawn w: Balance -= w.Amount; break;
        }
        Version++;
    }

    public MoneyWithdrawn Withdraw(decimal amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount > Balance) throw new InvalidOperationException("Insufficient funds.");
        return new MoneyWithdrawn(amount);
    }
}
```

Appending uses optimistic concurrency: the writer states the stream version it read, and the store rejects the append if another writer moved the stream on. That check replaces row locks for the aggregate.

## Worked Example: Rebuilding State

Suppose stream `account-42` holds `AccountOpened`, `MoneyDeposited(500)`, `MoneyWithdrawn(120)`. Replay starts at 0, the deposit makes it 500, and the withdrawal makes it 500 - 120 = 380, at version 3. `Withdraw(400)` is rejected because 400 > 380, so nothing is appended. `Withdraw(80)` succeeds, appends a fourth event, and the balance becomes 380 - 80 = 300.

## Projections and Read Models

Querying by replaying every stream is too slow for screens and reports, so
projections subscribe to events and build read models shaped for queries: an
`AccountSummary` table, a daily totals table, a search index. One event log can
feed many projections, and a projection can be deleted and rebuilt from scratch
when its shape changes, which is a major advantage over state tables.

```csharp
public sealed class AccountSummaryProjection
{
    public void Handle(AccountEvent e, AccountSummary row)
    {
        switch (e)
        {
            case MoneyDeposited d: row.Balance += d.Amount; break;
            case MoneyWithdrawn w: row.Balance -= w.Amount; break;
        }
    }
}
```

## Snapshots

A stream with 100,000 events is expensive to replay on every command. A snapshot
stores the folded state at a known version, for example balance 12,450 at
version 50,000; loading then replays only events after 50,000. Snapshots are a
cache, never the truth: if a snapshot is lost or its schema changes, delete it
and replay from the beginning. Snapshot every N events only if measurement
shows replay is actually a bottleneck.

## Eventual Consistency

Projections update asynchronously, so a read model may lag the event store by
milliseconds or seconds. A user who just deposited money might briefly see the
old balance on a summary screen. Design for it: show the command result from the
aggregate response, use read-your-writes tokens (wait until the projection has
processed at least version V), and never make a business decision from a stale
projection when the aggregate itself can be loaded.

## Common Pitfalls

- Modelling events as CRUD (`AccountUpdated` with every field) loses the intent
  and history that justify event sourcing.
- Changing an old event's schema in place breaks replay; version events or write
  upcasters that translate old shapes to new ones while reading.
- Putting secrets or personal data in events makes later erasure requests hard,
  because events are meant to be immutable; keep such data outside the log or
  encrypt it per subject so the key can be destroyed.
- Using event sourcing everywhere adds operational cost; simple reference data
  is usually better as plain tables.

## Key Takeaways

- Events are immutable facts and the log, not a state row, is the source of truth.
- Aggregates validate commands against replayed state and append with a version check.
- Projections build query-shaped read models and can be rebuilt from the log.
- Snapshots only speed up replay; they can always be discarded.
- Read models are eventually consistent, so design screens and decisions for lag.
