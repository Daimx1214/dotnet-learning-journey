# DDD Aggregate Roots in EF Core

## What an Aggregate Is

In Domain-Driven Design, an **aggregate** is a cluster of entities that must stay consistent together, treated as a single unit for data changes. The **aggregate root** is the one entity through which the outside world touches the cluster. All invariants — rules like "an order's total equals the sum of its lines" or "a booking cannot overlap another booking for the same room" — are enforced inside the root, and the whole aggregate is loaded and saved as one unit.

Typical example: an `Order` is the aggregate root; its `OrderLine` entities and its shipping `Address` value object belong to the aggregate. Nothing outside the aggregate holds a direct reference to an `OrderLine` — it is only reachable through its `Order`.

## Aggregate Boundaries

Draw the boundary where consistency is actually required, not where the object graph is convenient to navigate. Rules of thumb:

- One aggregate = one consistency boundary. If two entities can change independently without breaking a rule, they belong in different aggregates.
- Reference other aggregates by ID only, never by navigation property. `Order.CustomerId` (a `Guid`), not `Order.Customer`.
- Keep aggregates small. A root with hundreds of children is a loading and concurrency problem: EF Core loads the whole aggregate, and optimistic concurrency on the root's row version fails if any part changes.
- One transaction = one aggregate. If a use case needs to change two aggregates atomically, that is a design smell — use a domain event and eventual consistency instead.

## Owned Entities vs Navigation Properties

EF Core offers two ways to model things inside an aggregate, and they mean different things:

**Owned entities** (`OwnsOne` / `OwnsMany`) are value objects or tightly coupled parts with no identity of their own. An `Address` owned by `Order` lives in the same table (or a table EF Core manages for the owner) and cannot exist without its owner. Use owned types for value objects: addresses, money amounts, date ranges.

```csharp
public class Order
{
    public Guid Id { get; private set; }
    public Address ShippingAddress { get; private set; } = null!;
    public List<OrderLine> Lines { get; private set; } = new();
}

public class Address // value object, no Id
{
    public string Street { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Order>().OwnsOne(o => o.ShippingAddress);
}
```

**Navigation properties** are for entities with their own identity inside the aggregate. `OrderLine` has an `Id`, but it is still part of the `Order` aggregate: it is only ever reached through `Order.Lines`, and its foreign key points back to the root. Configure the relationship from the root side and keep the child collection encapsulated — a private setter and methods like `AddLine(...)` on the root, so invariants are checked at the point of change.

## Enforcing Invariants Inside the Root

Invariants live in the root's methods, not in the application service and not in a validator that runs after the fact. The root's public API should make an invalid state unrepresentable:

```csharp
public class Order
{
    public Guid Id { get; private set; }
    public OrderStatus Status { get; private set; }
    public List<OrderLine> Lines { get; private set; } = new();

    public decimal Total => Lines.Sum(l => l.LineTotal);

    public void AddLine(Product product, int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException("Only draft orders can change.");
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (Lines.Any(l => l.ProductId == product.Id))
            throw new InvalidOperationException("Product already on this order.");

        Lines.Add(new OrderLine(product.Id, product.Price, quantity));
    }

    public void Confirm()
    {
        if (Lines.Count == 0)
            throw new InvalidOperationException("Cannot confirm an empty order.");
        Status = OrderStatus.Confirmed;
    }
}
```

Note the private setters: EF Core can still materialise the entity (it sets properties via reflection or the constructor), but application code cannot bypass the root's methods and put the aggregate in an invalid state. Keep a parameterless constructor for EF Core, or use a constructor that sets the required state and let EF Core use it.

## Repositories Load Whole Aggregates

A repository is per aggregate root, not per entity. Its contract is: load the whole aggregate, save the whole aggregate. No repository for `OrderLine`, no query that returns a detached child.

```csharp
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    void Add(Order order);
}

public sealed class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;
    public OrderRepository(AppDbContext db) => _db = db;

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public void Add(Order order) => _db.Orders.Add(order);
}
```

`SaveChangesAsync` in the unit of work then persists the entire aggregate in one transaction, including added or removed lines, because EF Core tracks the whole graph. Add a `byte[] RowVersion` concurrency token on the root so two concurrent edits to the same aggregate fail loudly with `DbUpdateConcurrencyException` instead of silently overwriting each other.

## Common Mistakes

- **Lazy loading across aggregates.** `virtual` navigation properties that pull in another aggregate on demand hide extra queries and break the boundary. Disable lazy loading and `Include` explicitly.
- **Exposing the child collection as settable.** `public List<OrderLine> Lines { get; set; }` lets any caller replace the collection and skip the invariants. Private setter, mutation only through root methods.
- **One giant aggregate for the whole domain.** Loading a `Customer` with all its orders, each with all lines, on every request is slow and makes concurrency conflicts constant. Split by consistency boundary.
- **Anemic roots.** A root that is only properties, with the rules in a service class, is not DDD — it is a data bag, and the invariants will drift.

## Key Takeaways

- An aggregate is a consistency boundary; the aggregate root is the only entry point, and all invariants are enforced inside it.
- Reference other aggregates by ID, never by navigation property; one transaction changes one aggregate.
- Use owned entities for value objects with no identity (addresses, money), and navigation properties with private setters for child entities that belong to the aggregate.
- Enforce invariants in the root's methods with private setters, so invalid states cannot be constructed from outside.
- A repository is per aggregate root and always loads and saves the whole aggregate; use a `RowVersion` token on the root for optimistic concurrency.
- Keep aggregates small: a huge aggregate means slow loads and constant concurrency conflicts.
