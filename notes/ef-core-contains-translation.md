# How EF Core Translates Contains

`Contains` over a local collection is the standard way to filter by
a list of values, and EF Core translates it to a SQL `IN` clause.
How the values are sent changed significantly in EF Core 8, which
matters for query plan caching and large lists.

## The Basic Translation

```csharp
var ids = new List<int> { 1, 2, 3 };
var products = await db.Products
    .Where(p => ids.Contains(p.Id))
    .ToListAsync();
```

This becomes a `WHERE [p].[Id] IN (...)` filter. An empty collection
translates to a false condition such as `WHERE 0 = 1`, returning no
rows rather than generating invalid SQL.

## Parameters Versus Constants

Before EF Core 8, each value became its own parameter, so lists of
different lengths produced different SQL shapes and polluted the
plan cache. EF Core 8 sends the collection as a single parameter
using JSON or a table-valued approach depending on the provider; for
SQL Server it uses `OPENJSON` over a JSON array parameter by
default, keeping one stable query shape.

You can force the older behavior per query when needed.

```csharp
var products = await db.Products
    .Where(p => EF.Constant(ids).Contains(p.Id))
    .ToListAsync();
```

`EF.Constant` inlines the values as literals, and `EF.Parameter`
forces the single-parameter form; both exist for tuning edge cases.

## Large Lists

Very large `IN` lists are still a problem: thousands of values make
slow queries regardless of parameterization. For big sets, join
against a temp table, use a TVP through raw SQL, or filter in
batches. Also watch database parameter limits in older translation
modes; SQL Server allows at most 2,100 parameters per command.

## Pitfalls and When to Use

- `Contains` on a navigation collection (`p.Tags.Contains(tag)`) is a
  different translation, usually an `EXISTS` subquery; do not confuse
  the two.
- String `Contains` on a column becomes `LIKE` or `CHARINDEX`, not
  `IN`; check which overload you are calling.
- Nulls inside the list do not match `NULL` column values in SQL,
  because `IN` with `NULL` never evaluates to true.
- Prefer the default translation; reach for `EF.Constant` only when
  profiling shows plan-cache or estimation problems.

## Key Takeaways

- Local-collection `Contains` becomes a SQL `IN` filter.
- Empty lists safely return no rows.
- EF Core 8 sends one parameter, stabilizing query plans.
- `EF.Constant` and `EF.Parameter` tune the translation.
- Huge lists still need batching or a join strategy.
