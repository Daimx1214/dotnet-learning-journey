# EF Core Owned Types

Owned types let you model a value object — something with no identity of its own — as part of its owner entity. An `Address` belongs to a `Customer`; it has no key, no independent lifetime, and it is never queried on its own.

## Owned Type vs Entity

| | Entity | Owned type |
|---|---|---|
| Identity | Has its own key | No key; identified by its owner |
| Lifetime | Independent | Created/deleted with the owner |
| Querying | `DbSet<T>` / standalone | Only through the owner |
| Table | Own table (usually) | Same table as owner by default |

If a thing can exist without its owner, it is an entity. If it only makes sense as part of one owner, it is an owned type.

## Configuring with OwnsOne

```csharp
public class Address
{
    public required string Street { get; set; }
    public required string City { get; set; }
    public required string PostalCode { get; set; }
}

public class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public Address ShippingAddress { get; set; } = null!;
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Customer>().OwnsOne(c => c.ShippingAddress);
}
```

By default EF Core maps the owned type's properties into the **same table** as the owner (table splitting): columns `ShippingAddress_Street`, `ShippingAddress_City`, `ShippingAddress_PostalCode`. You can rename them with `Property(...)` inside the `OwnsOne` call.

## OwnsMany: Owned Collections

```csharp
public class Order
{
    public int Id { get; set; }
    public List<OrderLine> Lines { get; set; } = new();
}

modelBuilder.Entity<Order>().OwnsMany(o => o.Lines, line =>
{
    line.WithOwner().HasForeignKey("OrderId");
    line.Property<int>("Id");       // shadow key for the collection element
    line.HasKey("Id");
});
```

Owned collections cannot live in the owner's table, so EF Core creates a separate table for them, with a foreign key back to the owner and a shadow key for each element. Adding or removing an element from the list is tracked as an insert or delete of that row.

## Value Objects as Owned Types

Owned types are the natural home for DDD value objects: `Money`, `Address`, `DateRange`. Because the owned type is part of the owner, comparing owners compares their value objects, and deleting the owner deletes the value object automatically — no orphan rows, no cascade configuration.

```csharp
public class Money
{
    public decimal Amount { get; private set; }
    public required string Currency { get; private set; }
}

modelBuilder.Entity<Product>().OwnsOne(p => p.Price, money =>
{
    money.Property(m => m.Amount).HasColumnType("decimal(18,2)");
});
```

## Querying Owned Types

Owned types are always loaded with their owner — there is no `Include` needed for `OwnsOne`, and no lazy loading of them either. You filter on their properties through the owner:

```csharp
var customers = await context.Customers
    .Where(c => c.ShippingAddress.City == "Multan")
    .ToListAsync();
```

EF Core translates this to a predicate on the `ShippingAddress_City` column. For owned collections, `Where(o => o.Lines.Any(l => l.Quantity > 5))` translates to a join against the lines table.

## Limitations

- An owned type cannot have its own `DbSet` and cannot be the target of a navigation from another entity.
- An owned type instance cannot be shared between two owners; each owner gets its own copy in the database.
- Owned types cannot be configured with inheritance, and an owned type cannot itself own a collection that is also shared.
- Seeding owned types works through the owner's seed data only, using anonymous types with the owned property nested inside.
- Table splitting means a very wide owner plus several owned types can hit database column limits; for wide objects, map the owned type to its own table with `ToTable("Addresses")` inside the `OwnsOne` configuration.

## Key Takeaways

- Owned types model value objects: no key, no independent lifetime, deleted with the owner.
- `OwnsOne` maps into the owner's table by default (table splitting); `OwnsMany` always gets its own table.
- Owned types are always loaded with the owner and filtered through the owner's properties.
- An owned type cannot be shared between owners or queried on its own.
- Use owned types for `Address`, `Money`, and other value objects; use entities when the thing needs its own identity.
