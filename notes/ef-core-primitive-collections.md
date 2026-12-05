# EF Core Primitive Collections

A **primitive collection** is a property like `List<int>`, `string[]` or
`List<DateOnly>` on an entity — a collection of plain values, not of other
entities. EF Core 8 added first-class support for mapping them, so a list of
tags, scores or feature flags no longer needs a separate join table or a
hand-rolled value converter.

## The Two Mapping Strategies

EF Core maps a primitive collection in one of two ways, depending on the
database provider:

- **JSON column** (SQL Server 2022+, PostgreSQL, SQLite): the whole list is
  stored as one JSON document in a single column.
- **Separate table** (SQL Server 2016–2019, or when you ask for it): each
  element becomes a row in a hidden table, like a one-to-many without an
  entity type.

On SQL Server, EF Core picks JSON automatically when the server supports
`JSON` (SQL Server 2022+); on older versions it falls back to a table. You
can force either one explicitly.

```csharp
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Stored as a JSON array in one column (SQL Server 2022+),
    // or in a separate ProductTags table on older servers.
    public List<string> Tags { get; set; } = new();

    public List<int> Ratings { get; set; } = new();
}
```

No extra configuration is needed for the default. The migration creates a
column of type `nvarchar(max)` holding JSON such as `["sale","new","eco"]`,
or a table `ProductTags` with columns `ProductId`, `Tags` (and an ordering
column) when the table strategy is used.

## Forcing JSON or Table Mapping

Use `ToJson()` to demand a JSON column and `ToTable()`-style mapping (via
`OwnsMany` on older versions) to demand a table. `ToJson()` throws at model
build time if the provider cannot do JSON.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Product>()
        .Property(p => p.Tags)
        .ToJson(); // fail loudly instead of silently falling back to a table

    modelBuilder.Entity<Product>()
        .Property(p => p.Ratings)
        .HasColumnType("nvarchar(max)");
}
```

For a provider that has no JSON support at all, map the collection as a
table explicitly:

```csharp
modelBuilder.Entity<Product>()
    .OwnsMany(p => p.Tags, b =>
    {
        b.ToTable("ProductTags");
        b.WithOwner().HasForeignKey("ProductId");
    });
```

## Querying Primitive Collections

LINQ over a primitive collection translates to SQL. `Contains` becomes a
JSON or join check, `Count` counts the elements, and `Any` tests for the
presence of at least one matching element.

```csharp
// Products tagged "eco"
var eco = await db.Products
    .Where(p => p.Tags.Contains("eco"))
    .ToListAsync();

// Products with at least one 5-star rating
var fiveStar = await db.Products
    .Where(p => p.Ratings.Any(r => r == 5))
    .ToListAsync();

// Products with more than three tags
var manyTags = await db.Products
    .Where(p => p.Tags.Count > 3)
    .ToListAsync();
```

On SQL Server with JSON storage, `Tags.Contains("eco")` translates to
`JSON_VALUE` / `OPENJSON` checks; with table storage it becomes a
`WHERE EXISTS` over the join table. Either way the filtering happens in the
database — EF Core does not pull the whole table into memory.

Indexing a single element inside the collection also works:

```csharp
// First rating of each product (translates to JSON_VALUE on JSON storage)
var firstRatings = await db.Products
    .Select(p => new { p.Name, First = p.Ratings[0] })
    .ToListAsync();
```

## Updating a Collection

EF Core tracks the whole collection as one value. Mutating the list in place
marks the property as modified, and `SaveChanges` writes the entire new
JSON document (or rewrites the element rows) — there is no per-element
change tracking.

```csharp
var product = await db.Products.FindAsync(1);
product.Tags.Add("clearance");   // whole list is rewritten on SaveChanges
product.Ratings.Remove(1);       // same: the full Ratings array is stored
await db.SaveChangesAsync();
```

Because the entire list is rewritten, keep primitive collections small —
dozens of elements, not thousands. A list that grows unboundedly (event
history, audit entries) belongs in a real entity table with its own key.

## JSON vs Table Mapping: When to Choose Which

| Concern | JSON column | Separate table |
|---|---|---|
| Read whole list at once | Fast, one column | Needs a join |
| Filter by one element | Works, but no index on elements | Indexable, fast |
| Huge lists (1000+ items) | Document rewrite on every change | Per-row updates |
| Ordering | Preserved (array order) | Preserved via order column |
| Provider support | SQL Server 2022+, PostgreSQL, SQLite | Every provider |

Rule of thumb: use the default (JSON where available) for small lists you
mostly read whole — tags, flags, a handful of scores. Reach for a table
(or a real entity) when you filter by individual elements often, or when
the list can grow large.

## Worked Example: A Product with Tags and Scores

```csharp
var product = new Product
{
    Name = "Trail Shoes",
    Tags = new List<string> { "outdoor", "sale" },
    Ratings = new List<int> { 5, 4, 5 }
};
db.Products.Add(product);
await db.SaveChangesAsync();

// Stored JSON: Tags = ["outdoor","sale"], Ratings = [5,4,5]

var found = await db.Products
    .Where(p => p.Tags.Contains("sale") && p.Ratings.Contains(5))
    .SingleAsync();
// found.Name == "Trail Shoes": both Contains checks hit the same row.
```

## Key Takeaways

- EF Core 8 maps `List<T>` of primitives natively: JSON column on modern
  SQL Server, a hidden element table otherwise.
- No configuration is needed for the default; `ToJson()` forces JSON and
  fails loudly when the provider cannot do it.
- `Contains`, `Any`, `Count` and indexing translate to SQL — filtering
  happens in the database, not in memory.
- Updates rewrite the whole collection, so keep primitive collections
  small; unbounded lists belong in a real entity table.
- Prefer JSON for small read-whole lists (tags, flags); prefer a table
  when you filter by individual elements or need an index on them.
- Primitive collections are values, not entities: they have no key, no
  navigation, and no per-element change tracking.
