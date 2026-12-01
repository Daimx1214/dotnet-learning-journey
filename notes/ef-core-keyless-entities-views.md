# Keyless Entity Types in EF Core (Mapping to Views)

A **keyless entity type** is an EF Core entity with no primary key. It is declared with `HasNoKey()` and is used for data that is read-only by nature — most commonly **database views** and raw SQL query results. EF Core treats it as a query type: you can read from it, but you cannot track, insert, update, or delete through it.

## Declaring a Keyless Entity

```csharp
// A DTO-like class: plain properties, no key, no navigation properties
// that would make it a principal in a relationship.
public sealed class SalesSummary
{
    public string Region { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageOrderValue { get; set; }
}

// In the DbContext:
public DbSet<SalesSummary> SalesSummaries => Set<SalesSummary>();

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<SalesSummary>(b =>
    {
        b.HasNoKey();                              // keyless: read-only by design
        b.ToView("vw_SalesSummary");               // map to a database view
        b.Property(s => s.TotalRevenue).HasColumnType("decimal(18,2)");
    });
}
```

`ToView()` tells EF Core the entity maps to a view rather than a table. In queries EF Core generates `SELECT ... FROM vw_SalesSummary` exactly as it would for a table, but migrations will never try to create, alter, or drop it as a table.

## Mapping to a Database View

First create the view in the database. A view is a stored query — it computes its result on every read, so it always reflects current data.

```sql
CREATE VIEW vw_SalesSummary AS
SELECT
    c.Region,
    YEAR(o.OrderDate) AS Year,
    MONTH(o.OrderDate) AS Month,
    COUNT(*) AS OrderCount,
    SUM(o.Total) AS TotalRevenue,
    AVG(o.Total) AS AverageOrderValue
FROM dbo.Orders o
JOIN dbo.Customers c ON c.Id = o.CustomerId
GROUP BY c.Region, YEAR(o.OrderDate), MONTH(o.OrderDate);
```

Then query it like any other `DbSet`:

```csharp
// Read-only reporting query: top regions by revenue in 2026.
var topRegions = await db.SalesSummaries
    .Where(s => s.Year == 2026)
    .GroupBy(s => s.Region)
    .Select(g => new
    {
        Region = g.Key,
        Revenue = g.Sum(s => s.TotalRevenue),
        Orders = g.Sum(s => s.OrderCount)
    })
    .OrderByDescending(r => r.Revenue)
    .Take(5)
    .ToListAsync();

// Because the entity is keyless, EF Core runs this as a plain SELECT
// with AsNoTracking behaviour — no change tracking overhead.
```

## Raw SQL with FromSqlRaw

Keyless entities also work with raw SQL, which is handy for reporting queries that are awkward in LINQ:

```csharp
var summaries = await db.SalesSummaries
    .FromSqlRaw("""
        SELECT Region, Year, Month, OrderCount, TotalRevenue, AverageOrderValue
        FROM vw_SalesSummary
        WHERE Year = {0} AND TotalRevenue > {1}
        """, 2026, 10000m)
    .ToListAsync();
```

The returned columns must match the entity's properties by name. Always use parameter placeholders (`{0}`, `{1}`) — never interpolate user input into the SQL string.

## When to Use Keyless Entities

- **Read-only reporting**: monthly summaries, dashboards, and aggregates that are computed by a view or a stored query.
- **Views that join or aggregate**: anything whose result cannot be a single table row with a key.
- **Raw SQL result shapes**: stored procedures or ad-hoc queries mapped to a typed result.
- **Database-first views**: exposing an existing view to EF Core without pretending it is a table.

## Limitations

These are enforced by EF Core, not just conventions:

- **No change tracking**: keyless entities are always returned untracked. Calling `Add`, `Update`, or `Remove` on them throws.
- **No Add/Update/Delete**: `SaveChanges` will not persist changes to a keyless entity, because EF Core has no key to identify the row.
- **No relationships as principal**: a keyless entity cannot be the principal end of a relationship (there is no key for the foreign key to point at). It can be the dependent end in limited cases, but in practice treat it as standalone.
- **No `Find`**: `DbSet.Find` needs a key, so it is unavailable; use `FirstOrDefault` / `Where` instead.
- **No lazy loading**: without tracking there is no lazy loading either — include everything the query needs.

```csharp
var summary = new SalesSummary { Region = "Punjab", Year = 2026, Month = 12 };
db.SalesSummaries.Add(summary);   // throws InvalidOperationException:
                                  // "Unable to track an instance of type 'SalesSummary'
                                  //  because it does not have a primary key."
```

## Migrations Note: Views Are Not Created by Migrations

EF Core migrations scaffold tables from entity types, but **a view mapped with `ToView()` is not created by migrations**. The migration knows the view exists (so it will not try to create a table for it), but the view itself must be created with raw SQL in a migration:

```csharp
public partial class AddSalesSummaryView : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE VIEW vw_SalesSummary AS
            SELECT c.Region,
                   YEAR(o.OrderDate) AS Year,
                   MONTH(o.OrderDate) AS Month,
                   COUNT(*) AS OrderCount,
                   SUM(o.Total) AS TotalRevenue,
                   AVG(o.Total) AS AverageOrderValue
            FROM dbo.Orders o
            JOIN dbo.Customers c ON c.Id = o.CustomerId
            GROUP BY c.Region, YEAR(o.OrderDate), MONTH(o.OrderDate);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP VIEW vw_SalesSummary;");
    }
}
```

This keeps the view versioned alongside the schema. Remember to drop and recreate (or `ALTER`) the view in later migrations when its definition changes.

## Key Takeaways

- Keyless entity types are declared with `HasNoKey()` and are read-only by design: no tracking, no Add/Update/Delete.
- `ToView()` maps the entity to a database view; EF Core queries it like a table but migrations never manage it as one.
- They are the right shape for reporting: aggregates, joins, and raw SQL results mapped to a DTO-like class.
- `FromSqlRaw` works with keyless entities; always use parameter placeholders, never string interpolation.
- A keyless entity cannot be a relationship principal and has no `Find`, because there is no key to identify a row.
- Views are not created by migrations by default — create them with `migrationBuilder.Sql` in a migration's `Up` method.
