# EF Core Entity Splitting

Entity splitting maps one entity type across two or more tables. It is the
opposite of table splitting (where several entity types share one table):
here a single `Customer` entity might store its core columns in `Customers`
and its rarely used details in `CustomerDetails`, while your code still sees
one object. EF Core supports this from version 7 onwards.

## How It Works

The tables share the same primary key value. The main table holds the key
and some columns; each additional table holds the same key as both its
primary key and a foreign key back to the main table — a one-to-one
relationship at the database level that EF Core hides from your model.

Configuration uses `ToTable` for the main table and `SplitToTable` for each
additional one, listing which properties go where:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Customer>(entity =>
    {
        entity.ToTable("Customers");
        entity.Property(c => c.Id).HasColumnName("CustomerId");
        entity.Property(c => c.Name);

        entity.SplitToTable("CustomerDetails", table =>
        {
            table.Property(c => c.Id).HasColumnName("CustomerId");
            table.Property(c => c.Biography);
            table.Property(c => c.PhotoUrl);
        });
    });
}
```

Every property must be assigned to exactly one table, and the key property
appears in each `SplitToTable` call so EF Core knows the shared key column.
Migrations create both tables with the foreign key between them.

## Querying and Saving Behaviour

Because it is one entity, there is no `Include` to remember: loading a
`Customer` always joins `Customers` with `CustomerDetails`, and all
properties are populated. Saving inserts or updates rows in both tables in
one transaction. Deleting the entity deletes from both.

That always-join behaviour is the main cost. You cannot load "just the core
columns" through the entity; for that you project to a DTO selecting only
the properties you need, which lets EF Core skip the join if no
split-table columns are referenced:

```csharp
var names = await db.Customers
    .Select(c => new { c.Id, c.Name }) // no join needed
    .ToListAsync();
```

## When to Use It

Entity splitting fits when the database schema is not yours to change, or
when a deliberate design separates hot data from cold data:

- **Legacy schemas:** a normalized pair of tables already exists, but the
  domain model treats them as one concept.
- **Wide, sparse data:** large text or binary columns live in a side table
  so the main table stays narrow and cache-friendly for common queries.
- **Different access patterns:** rarely read columns are split away, and
  projections avoid touching them.

## Entity Splitting vs Table Splitting

| | Entity splitting | Table splitting |
| --- | --- | --- |
| Mapping | One entity → many tables | Many entities → one table |
| EF Core support | EF Core 7+ (`SplitToTable`) | EF Core 2.1+ (shared table, one-to-one) |
| Typical use | Legacy schema, hot/cold columns | Optional one-to-one dependent in same table |
| Query shape | Always joins the tables | Single table, no join |

Do not reach for entity splitting just to organize properties — a single
table with all columns is simpler and faster. Use it when the schema
demands it or the hot/cold separation is a measured win. If the "details"
are genuinely optional or have their own lifecycle, model them as a
separate entity with a one-to-one relationship instead; that gives you
explicit control over loading with `Include`.

## Key Takeaways

- Entity splitting (EF Core 7+) maps one entity across multiple tables that
  share the primary key, configured with `ToTable` plus `SplitToTable`.
- Loading the entity always joins the tables; projections that avoid
  split-table columns can skip the join.
- It suits legacy schemas and hot/cold column separation, not everyday
  modelling.
- Table splitting is the reverse mapping: several entities sharing one
  table.
