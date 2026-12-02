# EF Core Complex Types (EF Core)

Complex types, introduced in EF Core 8, are value objects that EF maps to columns of the *owning entity's* table — no separate table, no key, no identity of their own. An `Address` on a `Customer` or a `Money` amount on an `Order` becomes a proper type in your model instead of a handful of loose scalar properties, while the database stays exactly as flat as before. They are the long-awaited replacement for the awkward parts of owned types.

## Defining a Complex Type

Mark a class (or struct) with `[ComplexType]` and use it as a property of an entity. EF flattens its properties into columns of the entity's table, named `{Property}_{NestedProperty}` by default:

```csharp
[ComplexType]
public class Address
{
    public required string Street { get; set; }
    public required string City { get; set; }
    public required string PostalCode { get; set; }
    public string? Country { get; set; }
}

public class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required Address ShippingAddress { get; set; }
    public Address? BillingAddress { get; set; }
}
```

This maps to a single `Customers` table with columns `Id`, `Name`, `ShippingAddress_Street`, `ShippingAddress_City`, `ShippingAddress_PostalCode`, `ShippingAddress_Country`, and the same four `BillingAddress_*` columns. No join, no extra table, and a query for a customer reads the address in the same row it already reads. Nested complex types work too — an `Address` can contain a `GeoLocation` complex type, and the columns flatten one level further.

Configuration is available through the fluent API when the attribute is not enough:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Customer>().ComplexProperty(c => c.ShippingAddress, address =>
    {
        address.Property(a => a.PostalCode).HasMaxLength(10);
        address.Property(a => a.City).IsRequired();
    });
}
```

## Complex Types vs Owned Types

Owned types (`[Owned]` / `OwnsOne`) have existed since EF Core 2.0 and cover similar ground, but they carry baggage that complex types drop:

| | Complex type (EF 8+) | Owned type |
|---|---|---|
| Table | Same table as the owner, always | Same table by default, but can be split to its own table |
| Identity | None — pure value object | Has a shadow key, can be queried as its own entity type |
| Nullability | In EF 8, a complex type property is required by default (EF 9 added opt-in support for optional complex types) | Can be null; a null owned entity stores NULLs in all its columns |
| Collections | Not supported (a single value only) | `OwnsMany` is supported |
| Change tracking | Value comparison — the whole value is compared | Reference/identity tracking, like an entity |
| Constructor | Parameterless constructor required (EF 8) | Same, plus it supports more mapping options |

The practical rule: use a complex type for a plain value object (address, money, measurement, date range) that lives and dies with its owner and never needs its own table. Use an owned type when you need a collection of values (`OwnsMany`), a separate table, or nullability semantics that complex types do not offer in your EF version. The two can coexist in one model — nothing forces a single choice per project.

## Value Semantics and Change Tracking

A complex type behaves like a value: two `Address` instances with the same street, city, postal code, and country are equal, and EF compares them by value, not by reference. That has a concrete consequence for updates: mutating a property of the complex type in place (`customer.ShippingAddress.City = "Lahore"`) is detected by EF's snapshot comparison, because the snapshot holds a copy of the old value — so in-place mutation works. But replacing the whole instance (`customer.ShippingAddress = new Address { ... }`) also works and is the cleaner style for a value object. Either way, EF issues a plain `UPDATE` on the owner's row; there is no separate insert or delete for the complex type, because it has no row of its own.

Equality deserves a deliberate implementation. The recommended shape is a `record` or a class overriding `Equals`/`GetHashCode` on the value's properties, so two equal addresses compare equal in application code as well as in EF's snapshot comparison:

```csharp
[ComplexType]
public sealed record Money(decimal Amount, string Currency);
```

A `record` gives value equality for free. One warning: EF 8 requires complex types to have a parameterless constructor, so a positional `record` like the one above needs a parameterless constructor added (or use a `record class` with settable properties). Check the EF version's requirements before choosing the shape.

## Querying with Complex Types

A complex type is queried through its owner — there is no `DbSet<Address>`. In LINQ, its properties behave like ordinary nested properties, and EF translates them to the flattened columns:

```csharp
// Customers in a city: translates to a WHERE on ShippingAddress_City.
var inLahore = await db.Customers
    .Where(c => c.ShippingAddress.City == "Lahore")
    .ToListAsync();

// Project just the address: EF selects the four flattened columns.
var addresses = await db.Customers
    .Select(c => c.ShippingAddress)
    .ToListAsync();

// Order by a nested property.
var ordered = await db.Customers
    .OrderBy(c => c.ShippingAddress.PostalCode)
    .ToListAsync();
```

Because the value is stored in the owner's row, there is no `Include` to write and no join in the SQL — a query for customers costs exactly one table scan, which is the whole performance argument for complex types over a separate owned table. The one thing LINQ cannot do is filter on the complex value as a whole (`Where(c => c.ShippingAddress == someAddress)`) unless the type implements equality that EF can translate; comparing individual properties is the reliable form.

## Migrations: What Changes in the Database

Adding a complex type to an existing entity produces a migration that adds one column per property — `AddColumn("ShippingAddress_Street")`, and so on — and nothing else. Renaming a property inside the complex type renames its column, and renaming the complex-type property on the entity renames the column prefix. That makes complex types cheap to evolve, but it also means a complex type with many properties widens the owner's table quickly: an entity with three addresses carries twelve extra columns, and every query on the table reads them unless the query projects a subset. If a value object is wide and rarely needed, an owned type in its own table (or a JSON column) keeps the main table narrow.

## A Complete Example: Money on an Order

The most common complex type in real code is money — an amount plus a currency, which should never be a bare `decimal` that can be mixed with another currency's amount:

```csharp
[ComplexType]
public sealed record Money(decimal Amount, string Currency)
{
    // EF 8 requires a parameterless constructor on complex types.
    public Money() : this(0, "PKR") { }

    public static Money Zero(string currency) => new(0, currency);
    public Money Add(Money other)
    {
        if (other.Currency != Currency)
            throw new InvalidOperationException("Cannot add amounts in different currencies.");
        return this with { Amount = Amount + other.Amount };
    }
}

public class Order
{
    public int Id { get; set; }
    public required Money Total { get; set; }
    // Nullable complex type: supported from EF 9 onwards; on EF 8 keep this required.
    public Money? Discount { get; set; }
}
```

The `Orders` table gets `Total_Amount`, `Total_Currency`, `Discount_Amount`, `Discount_Currency` — and the `Add` method makes the currency rule unrepresentable to violate, which is the real win: the type system now enforces what used to be a comment in the code.

## Limitations to Know Before Adopting

Complex types are deliberately narrow, and the limits matter:

- **No key, no navigation, no inheritance.** A complex type cannot have a primary key, cannot hold a navigation property to an entity, and cannot participate in an inheritance hierarchy. It is data, not an entity.
- **No collections.** You cannot have a `List<Address>` complex-type property. Collections of value objects still need owned types (`OwnsMany`) or a JSON column.
- **No lazy loading, no separate query.** You cannot query `db.Set<Address>()` — complex types are not in the model as entity types, so they only load with their owner.
- **No table splitting.** A complex type always lives in the owner's table. If the value object grows large and is rarely needed, an owned type mapped to its own table (or a JSON column) is the better fit.
- **Required by default in EF 8.** A complex-type property is required unless the type is nullable-aware in a later version; a null complex value has nowhere to go in a flat table, so model it as nullable only if your EF version supports optional complex types (EF 9+).
- **JSON columns are a different feature.** EF 7+ can map an owned type to a JSON column (`ToJson()`); complex types map to flat columns. Do not confuse the two — JSON is for document-shaped values, complex types are for flat value objects.

## Key Takeaways

- Complex types (EF Core 8+) map a value object to columns of the owning entity's table — no separate table, no key, no identity.
- Define one with `[ComplexType]`; EF flattens its properties into `{Property}_{NestedProperty}` columns by default.
- Use complex types for plain value objects (address, money, measurement); use owned types when you need collections, a separate table, or richer nullability.
- Change tracking is by value: EF compares snapshots, so both in-place mutation and whole-value replacement are detected.
- Prefer a `record` (with a parameterless constructor) so equality works the same in application code as in EF's comparison.
- Limitations: no keys, no navigations, no inheritance, no collections, no separate queries, no lazy loading, and no table splitting.
- Do not confuse complex types with JSON columns — complex types are flat columns, JSON mapping is a separate owned-type feature.
