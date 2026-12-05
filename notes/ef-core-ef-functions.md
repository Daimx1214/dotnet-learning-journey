# EF.Functions: Calling Database Functions From LINQ

Not everything in a query maps to a C# method. `EF.Functions` is the
gateway to database functions — `LIKE`, `COLLATE`, date arithmetic — that
have no natural LINQ equivalent. EF Core translates these calls into SQL
at query time, so they run in the database, not in memory. The catch:
translation is provider-specific, and a function that works on SQL Server
may not exist on PostgreSQL or SQLite.

## Like: Pattern Matching in SQL

`EF.Functions.Like` maps to SQL `LIKE` and supports the standard wildcards
`%` (any sequence) and `_` (any single character).

```csharp
// Customers whose name contains "ali", case rules per the column collation
var matches = await context.Customers
    .Where(c => EF.Functions.Like(c.Name, "%ali%"))
    .ToListAsync();

// Names starting with "A" followed by exactly two characters: "Ali", "Amy"
var threeLetter = await context.Customers
    .Where(c => EF.Functions.Like(c.Name, "A__"))
    .ToListAsync();
```

Generated SQL (SQL Server):

```sql
SELECT [c].[Id], [c].[Name]
FROM [Customers] AS [c]
WHERE [c].[Name] LIKE N'%ali%'
```

The `%ali%` pattern cannot use a normal B-tree index efficiently — the
leading wildcard forces a scan. If this query is hot, consider a
full-text index instead. And never build the pattern from raw user input
without escaping: a user typing `%` matches everything. Escape with
`EF.Functions.Like(c.Name, pattern.Replace("%", "[%]"))` on SQL Server,
or use the overload that takes an escape character.

## Collate: Controlling Comparison Rules

`EF.Functions.Collate` applies a specific collation to a comparison,
overriding the column's default. It is how you ask for a case-sensitive
(or accent-sensitive) comparison on a column whose default collation is
case-insensitive.

```csharp
// Case-sensitive match on SQL Server, even if the column is CI
var exact = await context.Users
    .Where(u => EF.Functions.Collate(u.Username, "SQL_Latin1_General_CP1_CS_AS") == "Daim")
    .ToListAsync();
```

Generated SQL:

```sql
SELECT [u].[Id], [u].[Username]
FROM [Users] AS [u]
WHERE [u].[Username] COLLATE SQL_Latin1_General_CP1_CS_AS = N'Daim'
```

Collation names are provider-specific — `SQL_Latin1_General_CP1_CS_AS`
is SQL Server; PostgreSQL uses names like `"C"` or `"en_US.utf8"`, and
SQLite barely supports collations at all (it has `BINARY`, `NOCASE`,
`RTRIM` built in). A `Collate` call that works in development on SQLite
may fail, or silently behave differently, in production on SQL Server.
Test collation-sensitive queries against the real provider.

## DateDiff Functions: Date Arithmetic in the Database

`EF.Functions.DateDiffDay`, `DateDiffMonth`, `DateDiffYear`, and their
siblings (`DateDiffHour`, `DateDiffMinute`, `DateDiffSecond`,
`DateDiffMillisecond`, `DateDiffMicrosecond`, `DateDiffNanosecond`)
compute the difference between two dates in the given unit, in SQL.

```csharp
// Orders placed in the last 30 days
var recent = await context.Orders
    .Where(o => EF.Functions.DateDiffDay(o.PlacedAt, DateTime.UtcNow) <= 30)
    .ToListAsync();

// Subscriptions expiring within a week
var expiring = await context.Subscriptions
    .Where(s => EF.Functions.DateDiffDay(DateTime.UtcNow, s.ExpiresAt) is >= 0 and <= 7)
    .ToListAsync();
```

Generated SQL (SQL Server):

```sql
SELECT [o].[Id], [o].[PlacedAt]
FROM [Orders] AS [o]
WHERE DATEDIFF(day, [o].[PlacedAt], @__utcNow_0) <= 30
```

Beware the semantics: `DATEDIFF` counts **boundary crossings**, not
elapsed time. `DATEDIFF(day, '2026-12-05 23:59', '2026-12-06 00:01')` is
1, even though only 2 minutes elapsed. If you need true elapsed time,
compare the dates directly (`o.PlacedAt >= DateTime.UtcNow.AddDays(-30)`)
— it is also more index-friendly, since a function on the column blocks
index seeks.

## Other Useful Members

```csharp
// Free-text search (SQL Server full-text index required)
var hits = await context.Articles
    .Where(a => EF.Functions.FreeText(a.Body, "entity framework"))
    .ToListAsync();

// Build a date from parts, in SQL (SQL Server provider)
var onDate = await context.Orders
    .Where(o => o.PlacedAt.Date == EF.Functions.DateFromParts(2026, 12, 5))
    .ToListAsync();
```

Also available, provider permitting: `EF.Functions.Contains` (full-text
`CONTAINS`), and the JSON helpers on newer providers. `EF.Functions`
members only translate inside LINQ queries over entity sets — they cannot
be interpolated into raw SQL strings. Always check the provider docs — the
`Microsoft.EntityFrameworkCore.SqlServer` / `.Npgsql` / `.Sqlite`
function mappings differ, and EF Core throws a translation failure at
runtime (not compile time) for unsupported combinations.

## Worked Example: DateDiffDay Boundary Trap

Two orders and a reference time of 2026-12-05 12:00 UTC:

| Order | PlacedAt | `DateDiffDay(PlacedAt, now)` | Elapsed time |
|---|---|---|---|
| A | 2026-12-01 12:00 | 4 | exactly 4 days |
| B | 2026-12-04 23:59 | 1 | 12 hours 1 minute |
| C | 2026-12-05 11:59 | 0 | 1 minute |

`DateDiffDay` returns 4, 1, and 0 — the count of midnight boundaries
crossed. Order B is only 12 hours old but counts as "1 day old", and an
order placed 23 hours 59 minutes ago at 12:01 yesterday would also
return 1. So a filter like `DateDiffDay(o.PlacedAt, now) <= 30` includes
orders up to just under 31 days old (an order placed just after midnight
30 days ago is almost 31 days old but only crosses 30 midnights). For
"last 30 days" semantics, prefer
`o.PlacedAt >= DateTime.UtcNow.AddDays(-30)`, which measures true
elapsed time and can use an index on `PlacedAt`.

## Key Takeaways

- `EF.Functions` exposes database functions (`Like`, `Collate`,
  `DateDiffDay`, full-text search) that LINQ has no equivalent for,
  translated to SQL at query time.
- `Like` supports `%` and `_` wildcards; a leading `%` forces a scan,
  and user input must be escaped or `%` matches everything.
- `Collate` overrides comparison rules per query, but collation names
  are provider-specific — test against the real database.
- `DateDiffDay` counts midnight boundaries crossed, not elapsed time;
  for "last N days" filters, compare dates directly instead.
- `EF.Functions` members only translate inside LINQ queries over entity
  sets — not in raw SQL strings.
- Unsupported function/provider combinations fail at runtime with a
  translation error, so verify each `EF.Functions` call against the
  provider you deploy to.
