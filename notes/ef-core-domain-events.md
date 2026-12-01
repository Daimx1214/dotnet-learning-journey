# Domain Events in EF Core

A **domain event** is a record that something important happened in the domain — `OrderPlaced`, `PaymentReceived`, `UserRegistered`. Instead of the aggregate calling email services, message buses, or other aggregates directly, it raises an event. Something else listens and reacts. That decoupling is the whole point: the aggregate stays focused on its own invariants, and side effects live elsewhere.

## Why Bother?

Without domain events, an `Order.Place()` method ends up calling the email service, the inventory service, and the analytics tracker. The aggregate now depends on infrastructure, is hard to test, and a failure in the email service can break placing an order. With events, `Place()` just changes state and records `OrderPlaced`. The infrastructure reacts afterwards.

```csharp
// Without events: the aggregate knows about email, inventory, analytics.
public void PlaceOrderWithoutEvents(IEmailService email, IInventoryService inventory)
{
    Status = OrderStatus.Placed;
    email.SendConfirmation(this);      // side effect inside the domain
    inventory.ReserveItems(Items);     // another side effect
}

// With events: the aggregate only records what happened.
public void PlaceOrder()
{
    Status = OrderStatus.Placed;
    AddDomainEvent(new OrderPlacedEvent(Id, CustomerId, Total));
}
```

## The IDomainEvent and IHasDomainEvents Pattern

```csharp
// A marker for every event. Immutable: events describe the past, never change.
public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}

public record OrderPlacedEvent(Guid OrderId, Guid CustomerId, decimal Total)
    : IDomainEvent
{
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}

// Entities that can raise events expose them for collection.
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }
    void AddDomainEvent(IDomainEvent domainEvent);
    void ClearDomainEvents();
}

public abstract class Entity : IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}
```

## Collecting Events in SaveChanges

EF Core's `DbContext` tracks every entity it materialises. Overriding `SaveChangesAsync` lets you harvest events from all tracked aggregates before (or after) the save, without the aggregates knowing about the dispatcher.

```csharp
public class AppDbContext : DbContext
{
    private readonly IDomainEventDispatcher _dispatcher;

    public AppDbContext(DbContextOptions<AppDbContext> options, IDomainEventDispatcher dispatcher)
        : base(options) => _dispatcher = dispatcher;

    public DbSet<Order> Orders => Set<Order>();

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // 1. Collect events from all tracked aggregates.
        var events = ChangeTracker.Entries<IHasDomainEvents>()
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        // 2. Save the state change first.
        int result = await base.SaveChangesAsync(ct);

        // 3. Clear events so a later SaveChanges on the same context does not re-fire them.
        foreach (var entry in ChangeTracker.Entries<IHasDomainEvents>())
            entry.Entity.ClearDomainEvents();

        // 4. Dispatch after the transaction commits.
        await _dispatcher.DispatchAsync(events, ct);
        return result;
    }
}
```

An interceptor (`ISaveChangesInterceptor`) achieves the same thing without subclassing the context — useful when the `DbContext` is generated or shared. The override is simpler and easier to read for most apps.

## Dispatching with a MediatR-Style Dispatcher

The dispatcher maps each event to its handlers. MediatR's `INotification`/`INotificationHandler<T>` fits naturally, but a small hand-rolled dispatcher avoids the dependency when you only need events.

```csharp
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken ct);
}

// Thin wrapper over MediatR: each domain event is also a notification.
public sealed class MediatRDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IMediator _mediator;
    public MediatRDomainEventDispatcher(IMediator mediator) => _mediator = mediator;

    public async Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var domainEvent in events)
            await _mediator.Publish(domainEvent, ct);
    }
}

// A handler reacts to the event. It lives in the application layer, not the domain.
public sealed class OrderPlacedEmailHandler : INotificationHandler<OrderPlacedEvent>
{
    private readonly IEmailService _email;
    public OrderPlacedEmailHandler(IEmailService email) => _email = email;

    public async Task Handle(OrderPlacedEvent notification, CancellationToken ct)
    {
        await _email.SendOrderConfirmationAsync(notification.OrderId, notification.CustomerId, ct);
    }
}
```

## OrderPlaced End to End

```csharp
// 1. Domain: the aggregate raises the event.
var order = new Order(customerId, items);
order.PlaceOrder();

// 2. Application: add and save. SaveChanges harvests and dispatches.
dbContext.Orders.Add(order);
await dbContext.SaveChangesAsync();

// 3. Handlers run after the save: email sent, inventory reserved, analytics recorded.
```

## Ordering and Transactional Caveats

These are the parts people get wrong:

- **Events dispatch after commit.** If a handler runs before the transaction commits and the commit then fails, the handler acted on data that never persisted. Dispatch after `base.SaveChangesAsync` returns, as above.
- **Dispatch is not transactional.** If the process crashes between the commit and the dispatch, the event is lost. If a handler throws after the commit, the database change stays but the side effect may not happen. For anything that must not be lost, use the **outbox pattern**: write the event to an `OutboxMessages` table inside the same `SaveChanges` transaction, then have a background relay publish it.
- **Handler failures need a policy.** A throwing email handler should not roll back an already-committed order. Log it, retry with backoff, or dead-letter it — decide per handler, and never let one handler's failure silently swallow the others.
- **Ordering across aggregates is not guaranteed.** If two aggregates raise events in one `SaveChanges`, dispatch order follows collection order, but handlers run independently. Do not build logic that assumes handler A always finishes before handler B starts.

## Key Takeaways

- Domain events decouple side effects from aggregates: the aggregate records what happened, handlers react.
- `IDomainEvent` plus `IHasDomainEvents` on a base `Entity` class is the standard, low-ceremony pattern.
- Collect events in a `SaveChangesAsync` override (or a save-changes interceptor) so aggregates never know about the dispatcher.
- Dispatch events after the transaction commits, never before, or handlers can act on data that never persisted.
- A MediatR-style dispatcher maps events to handlers; handlers live in the application layer, not the domain.
- Dispatch is not transactional: for events that must not be lost, persist them with the outbox pattern instead.
