# EF Core Query Translation Failures

EF Core translates LINQ queries into SQL. When part of a query cannot be translated — a custom C# method, an unsupported string operation, arithmetic on a type the provider does not know — EF Core does not silently fall back to evaluating it in memory. Since EF Core 3.0, untranslatable code anywhere except the final projection throws an `InvalidOperationException`: "The LINQ expression ... could not be translated."

## What Fails Translation

```csharp
// Throws: EF Core cannot translate the custom method to SQL.
var recent = await db.Orders
    .Where(o => IsRecent(o.CreatedAt))
    .ToListAsync();

static bool IsRecent(DateTime d) => d > DateTime.UtcNow.AddDays(-7);
```

Common culprits: your own helper methods in `Where`/`OrderBy`/`GroupBy`, `string` methods with no SQL equivalent, `DateTime` math the provider does not map, and comparing objects instead of their key values. The fix is to express the predicate with translatable operations — here, compute the cutoff in C# first and compare against a parameter:

```csharp
var cutoff = DateTime.UtcNow.AddDays(-7);
var recent = await db.Orders
    .Where(o => o.CreatedAt > cutoff)   // translates to a WHERE with a parameter
    .ToListAsync();
```

## Client Evaluation: Where It Is Still Allowed

Client evaluation is allowed only in the top-level projection (the final `Select`), because by then the rows are already filtered by SQL:

```csharp
var summaries = await db.Orders
    .Where(o => o.Total > 100)                       // SQL
    .Select(o => new { o.Id, Label = Format(o) })   // client, per returned row
    .ToListAsync();
```

That is still a cost to be aware of: `Format(o)` runs for every returned row, and EF Core must pull all columns `Format` might touch.

## AsEnumerable: The Explicit Boundary

Calling `AsEnumerable()` (or `ToListAsync()`) switches from `IQueryable` to in-memory LINQ. Everything after it runs on the client:

```csharp
var filtered = db.Orders
    .Where(o => o.Total > 100)        // SQL
    .AsEnumerable()                    // boundary: rows are fetched here
    .Where(o => IsRecent(o.CreatedAt)) // C#, on already-fetched rows
    .ToList();
```

Use this deliberately and late: put every translatable filter before the boundary, or you drag the whole table into memory.

## EF.Functions and Provider Functions

For SQL features LINQ has no syntax for, `EF.Functions` exposes provider-mapped functions such as `EF.Functions.Like(o.Name, "A%")`, `EF.Functions.Collate(...)`, and on SQL Server `EF.Functions.DateDiffDay(start, end)`. These exist only inside queries; calling them on the client throws.

Compiled queries (`EF.CompileAsyncQuery`) do not help here: they cache the translation of a query that already translates. An untranslatable query fails the same way, just from a compiled delegate.

## Diagnosing

- `query.ToQueryString()` shows the generated SQL without executing — if it throws, the query does not translate.
- Enable logging with `.LogTo(Console.WriteLine)` on the options builder (and `EnableSensitiveDataLogging()` only in development) to see the SQL actually sent.
- Shrink the query piece by piece: remove `Where` clauses until it translates, then rewrite the offending clause.

## Pitfalls

- A query that worked in EF Core 2.x may throw in 3.0+ because silent client evaluation was removed — this is by design, to surface accidental full-table scans.
- `AsEnumerable()` placed too early compiles fine and returns correct results, just slowly.
- String comparisons translate to database collation rules, so case-sensitivity can differ from C#.

## Key Takeaways

- Since EF Core 3.0, untranslatable LINQ outside the final projection throws instead of silently evaluating on the client.
- Rewrite predicates with translatable operations and precomputed parameters.
- `AsEnumerable()` is the explicit client boundary — place it as late as possible.
- `EF.Functions` covers SQL-only features; compiled queries cache translation but cannot fix a query that does not translate.
