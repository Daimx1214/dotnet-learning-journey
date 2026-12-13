# EF.Functions and Custom DbFunctions

`EF.Functions` exposes database functions inside LINQ queries so they are
translated to SQL instead of evaluated in memory. You can also map your own
CLR methods to SQL scalar functions with `HasDbFunction`.

## Built-In Functions

```csharp
var recent = await db.Orders
    .Where(o => EF.Functions.DateDiffDay(o.CreatedAt, DateTime.UtcNow) <= 7)
    .Where(o => EF.Functions.Like(o.Reference, "INV-%"))
    .ToListAsync();
```

Common SQL Server functions include `Like`, `DateDiffDay` (and the other
`DateDiff*` units), `DateFromParts`, `Collate`, and `Contains`/`FreeText`
for full-text search. Availability is provider-specific: `DateDiffDay`
exists in the SQL Server provider, not in every provider.

These methods are translation markers. Calling one outside a query — for
example `EF.Functions.Like("abc", "a%")` in plain C# — throws, because
there is no client-side implementation.

## Mapping a Custom Scalar Function

Suppose the database has `dbo.NormalizeCode(@value)`:

```csharp
public static class DbFunctions
{
    public static string NormalizeCode(string value)
        => throw new NotSupportedException("Only for use in EF Core queries.");
}

modelBuilder.HasDbFunction(typeof(DbFunctions).GetMethod(nameof(DbFunctions.NormalizeCode))!)
    .HasName("NormalizeCode")
    .HasSchema("dbo");
```

Usage looks like an ordinary method call, but EF Core translates it:

```csharp
var rows = await db.Items
    .Where(i => DbFunctions.NormalizeCode(i.Code) == "ABC")
    .ToListAsync();
// WHERE [dbo].[NormalizeCode]([i].[Code]) = N'ABC'
```

The stub body is never executed in a translated query; throwing makes
accidental client-side use fail loudly. `HasDbFunction` can also be
declared with a lambda: `modelBuilder.HasDbFunction(() => DbFunctions.NormalizeCode(default!))`.

## IsBuiltIn and Nullability

For functions that already exist in the database engine (no schema, no
`dbo.` prefix), set `.IsBuiltIn(true)`:

```csharp
modelBuilder.HasDbFunction(typeof(DbFunctions).GetMethod(nameof(DbFunctions.Soundex))!)
    .HasName("SOUNDEX")
    .IsBuiltIn(true);
```

By default EF Core assumes the function returns null if any argument is
null, which affects generated SQL null checks. If your function handles
nulls itself, add `.HasParameter(...).PropagatesNullability(false)` per
parameter, or mark the return with appropriate nullability.

## Pitfalls

- Scalar UDFs in a `WHERE` clause can defeat index usage and, on older SQL
  Server versions, force row-by-row execution. Prefer built-in expressions
  where possible; SQL Server 2019+ can inline some scalar UDFs.
- A mapped function used in a part of the query EF Core evaluates on the
  client (for example after `AsEnumerable()`) throws at runtime.
- The function must actually exist in the database; EF Core does not create
  it via migrations from `HasDbFunction` alone — add it with raw SQL in a
  migration.

## Key Takeaways

- `EF.Functions` methods are SQL translation markers, not callable C# logic.
- `HasDbFunction` maps a stub CLR method to a SQL scalar function by name
  and schema.
- `.IsBuiltIn(true)` is for engine functions without a schema prefix.
- Null-propagation assumptions affect generated SQL; configure them when
  the function handles nulls.
- UDFs in predicates can hurt index use — measure before relying on them.
