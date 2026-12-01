# The Outbox Pattern with EF Core

The outbox pattern solves a classic distributed-systems problem: **how do you atomically update the database and publish a message?** If you save the entity and then publish to the broker, a crash between the two leaves the database changed with no message sent. If you publish first and then save, a crash leaves a message about a change that never happened. There is no way to make a database transaction and a broker publish atomic — unless the message itself is written to the database first.

## The Problem

```csharp
// NOT atomic: two separate systems, no shared transaction.
dbContext.Orders.Add(order);
await dbContext.SaveChangesAsync();          // 1. database commit
await messageBus.PublishAsync(new OrderPlaced(order.Id));  // 2. broker publish

// Crash between 1 and 2 -> order exists, nobody was told.
// Crash during 2 -> unclear whether the message went out.
```

The two-phase-commit alternative exists in theory but is rarely available (and almost never desirable) across a database and a message broker. The outbox pattern replaces it with a simpler idea.

## The OutboxMessages Table

Add a table to the **same database** as your entities. Events are rows in it, written in the same `SaveChanges` transaction as the entity change — so either both are committed or neither is.

```csharp
public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // The event type, e.g. "OrderPlaced". The consumer uses it to route the message.
    public string Type { get; set; } = string.Empty;

    // The serialized event payload (JSON).
    public string Payload { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Null until the relay has published the message.
    public DateTime? ProcessedAt { get; set; }

    // Optional: retry bookkeeping.
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
}

// In the DbContext:
public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<OutboxMessage>(b =>
    {
        b.HasKey(m => m.Id);
        b.Property(m => m.Type).HasMaxLength(200).IsRequired();
        b.Property(m => m.Payload).IsRequired();
        b.HasIndex(m => new { m.ProcessedAt, m.CreatedAt });
    });
}
```

## Saving the Event and the Entity in One Transaction

```csharp
public async Task PlaceOrderAsync(Order order, CancellationToken ct)
{
    dbContext.Orders.Add(order);

    // The event is just another row in the same transaction.
    var @event = new OrderPlacedEvent(order.Id, order.CustomerId, order.Total);
    dbContext.OutboxMessages.Add(new OutboxMessage
    {
        Type: nameof(OrderPlacedEvent),
        Payload: JsonSerializer.Serialize(@event)
    });

    // One SaveChanges: order AND outbox row commit together, or neither does.
    await dbContext.SaveChangesAsync(ct);
}
```

If `SaveChanges` fails, nothing was published and nothing was saved — the caller retries the whole operation. If it succeeds, the event is durably stored and guaranteed to be published eventually.

## The Background Relay Service

A hosted background service polls the table for unprocessed rows, publishes them, and marks them processed. It runs in the same application (or a separate worker) and needs no coordination with the request path.

```csharp
public sealed class OutboxRelayService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly IMessageBus _bus;

    public OutboxRelayService(IServiceProvider services, IMessageBus bus)
    {
        _services = services;
        _bus = bus;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessBatchAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var batch = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(100)
            .ToListAsync(ct);

        foreach (var message in batch)
        {
            try
            {
                await _bus.PublishAsync(message.Type, message.Payload, ct);
                message.ProcessedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                // Leave ProcessedAt null: the next poll retries it.
                message.RetryCount++;
                message.LastError = ex.Message;
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
```

For higher throughput, claim rows with an atomic update (`UPDATE ... WHERE ProcessedAt IS NULL` with a `LockedUntil` or a worker id) so multiple relay instances do not publish the same row twice — or accept the duplicate and rely on the next section.

## At-Least-Once Delivery and Idempotent Consumers

The relay can crash after publishing but before marking the row processed. The next poll will publish the message **again**. The outbox therefore guarantees **at-least-once** delivery, never exactly-once. Consumers must be **idempotent**: processing the same event twice must have the same effect as processing it once.

```csharp
// Idempotent consumer: the event id is the deduplication key.
public async Task HandleOrderPlacedAsync(OrderPlacedEvent @event, CancellationToken ct)
{
    // If this event id was already handled, skip it.
    bool alreadyHandled = await db.ProcessedEvents
        .AnyAsync(e => e.EventId == @event.EventId, ct);
    if (alreadyHandled) return;

    await emailService.SendOrderConfirmationAsync(@event.OrderId, ct);

    db.ProcessedEvents.Add(new ProcessedEvent { EventId = @event.EventId });
    await db.SaveChangesAsync(ct);
}

// Alternatively, make the operation itself naturally idempotent:
// an upsert keyed on OrderId, or a state transition that is a no-op when repeated.
```

Give every event a stable `EventId` (the outbox row's `Id` works) and persist handled ids in the consumer's own database, in the same transaction as the consumer's work.

## Cleaning Up Processed Rows

Processed rows accumulate forever unless removed. A nightly job deletes rows older than a retention window (keep a few days for debugging and replay):

```sql
-- Run nightly: delete messages processed more than 7 days ago.
DELETE FROM OutboxMessages
WHERE ProcessedAt IS NOT NULL
  AND ProcessedAt < DATEADD(day, -7, SYSUTCDATETIME());
```

Or do it from the relay itself on a timer. Keep the retention window long enough to investigate a missed message, short enough that the table stays small and the `ProcessedAt` index stays useful.

## Key Takeaways

- The outbox pattern makes a database write and a message publish atomic by writing the message to a table in the same transaction.
- The `OutboxMessages` table stores Id, Type, Payload, CreatedAt, and ProcessedAt; the relay polls for rows with a null ProcessedAt.
- Saving the entity and the event in one `SaveChanges` call means either both commit or neither does.
- A background relay service publishes pending rows and marks them processed, retrying failures on the next poll.
- Delivery is at-least-once, so consumers must be idempotent — deduplicate on a stable event id or make the operation itself repeatable.
- Clean up processed rows on a schedule (e.g. older than 7 days) so the outbox table does not grow forever.
