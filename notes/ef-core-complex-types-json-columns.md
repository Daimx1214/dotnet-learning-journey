# EF Core Complex Types Mapped to JSON Columns

A complex type is a value object with no identity of its own, such as an address
inside a customer. EF Core introduced complex types in EF Core 8, mapping them by
default to extra columns on the owner's table (table splitting). Mapping a complex
property to a single JSON column with `ToJson()` arrived in EF Core 10; before
that, JSON columns were available for owned types (since EF Core 7), which carry
a hidden key and are now the older approach for this job.

## Defining a Complex Type

Mark the type with `[ComplexType]` or configure it in `OnModelCreating`. It has
no key property, cannot be queried as its own `DbSet`, and two equal values are
interchangeable, which matches value-object semantics in the domain model.

```csharp
[ComplexType]
public sealed class Address
{
    public string Street { get; set; } = "";
    public string City { get; set; } = "";
    public string PostalCode { get; set; } = "";
}

public sealed class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Address ShippingAddress { get; set; } = new();
}
```

## Mapping to a JSON Column with ToJson

Without `ToJson()`, EF Core creates `ShippingAddress_Street`,
`ShippingAddress_City`, and `ShippingAddress_PostalCode` columns. Adding
`ToJson()` stores the whole value as one JSON document instead:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Customer>()
        .ComplexProperty(c => c.ShippingAddress, a => a.ToJson());
}
```

A row then looks like `Id = 7`, `Name = "Ayesha"`, and a `ShippingAddress` column
containing `{"Street":"12 Canal Road","City":"Multan","PostalCode":"60000"}`.
On SQL Server 2025 and Azure SQL the column uses the native `json` type; on older
SQL Server versions it is a text column, and on PostgreSQL with Npgsql it is
`jsonb`. Collections of complex types (EF Core 10) must use JSON, because a list
cannot be flattened into columns.

## Querying Inside the JSON

LINQ predicates on nested properties are translated to the provider's JSON
functions, so filtering stays in the database rather than in memory:

```csharp
var inMultan = await db.Customers
    .Where(c => c.ShippingAddress.City == "Multan")
    .ToListAsync();
```

On SQL Server this becomes a `JSON_VALUE` extraction compared to `'Multan'`.
Projections such as `Select(c => c.ShippingAddress.City)` translate the same
way. Not every LINQ shape translates, though: arbitrary string methods or
client-side functions on nested values can throw a translation error, so check
the generated SQL with `ToQueryString()` when a query looks expensive.

## Updating Values

Because the complex value has no identity, you replace or mutate the property on
the tracked entity and call `SaveChangesAsync`; EF Core compares the JSON value
and rewrites the column when it changed:

```csharp
var customer = await db.Customers.FindAsync(7);
customer!.ShippingAddress.City = "Lahore";
await db.SaveChangesAsync();
```

There is no separate row to insert or delete, and the same `Address` instance
can be assigned to two customers without the shared-instance problems owned
types had.

## When JSON Beats Table Splitting

Prefer plain columns when you filter, join, index, or constrain those fields
often, because relational columns are cheaper to index and enforce. Prefer JSON
when the value is read and written as a whole, its shape varies, or it is a
collection. A JSON column also keeps the table narrow when a value object has
many rarely-queried properties.

## Common Pitfalls

- Calling `ToJson()` on a complex property in EF Core 8 or 9 does not compile;
  those versions only support JSON for owned types. Check the EF Core version
  before copying examples from newer documentation.
- Filtering on an unindexed JSON path scans the table; add a computed column or
  provider-specific JSON index for hot paths, or use table splitting instead.
- Renaming a property renames the JSON key, so existing documents silently lose
  that value on read unless you migrate the stored JSON.
- Storing data you must enforce with foreign keys or unique constraints inside
  JSON gives up those database guarantees.

## Key Takeaways

- Complex types (EF Core 8) are identity-less value objects mapped inline by default.
- `ComplexProperty(...).ToJson()` (EF Core 10) stores the value as one JSON column.
- LINQ on nested properties translates to JSON functions; verify with `ToQueryString()`.
- Choose JSON for whole-value access and collections, columns for frequent filtering.
- Property renames change JSON keys, so migrate stored documents deliberately.
