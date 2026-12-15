# EF Core Query Tags with TagWith

When a slow query shows up in production, the hardest part is often not
fixing it but finding which line of application code produced it. EF Core
query tags solve that: they embed a comment in the generated SQL so the
query can be traced back to its source.

## TagWith and TagWithCallSite

`TagWith` attaches a free-text string to a LINQ query. It is available on
any `IQueryable<T>` and can be called anywhere in the chain, though putting
it first reads best.

```csharp
var orders = await context.Orders
    .TagWith("OrderService.GetRecentOrders")
    .Where(o => o.PlacedAt >= cutoff)
    .OrderByDescending(o => o.PlacedAt)
    .ToListAsync();
```

`TagWithCallSite` (EF Core 6+) needs no argument: it captures the file
path and line number of the call site automatically, which stays correct
when code moves.

```csharp
var orders = await context.Orders
    .TagWithCallSite()
    .Where(o => o.PlacedAt >= cutoff)
    .ToListAsync();
```

Both can be combined, and `TagWith` can be called more than once; each
tag becomes its own comment line.

## What the generated SQL looks like

The tag is emitted as a SQL comment at the top of the statement:

```sql
-- OrderService.GetRecentOrders

SELECT [o].[Id], [o].[CustomerId], [o].[PlacedAt], [o].[Total]
FROM [Orders] AS [o]
WHERE [o].[PlacedAt] >= @__cutoff_0
ORDER BY [o].[PlacedAt] DESC
```

With `TagWithCallSite`, the comment contains the source file and line,
for example `-- File: OrderService.cs:42`. The comment is part of the
command text sent to the database, so it is visible everywhere the SQL
text is visible.

## Finding tagged queries in the database

Because the comment travels with the SQL, you can search for it in the
tools you already use for performance work:

- **Query Store**: filter `sys.query_store_query_text` with
  `WHERE query_sql_text LIKE '%OrderService.GetRecentOrders%'` to get
  execution counts, durations, and plans for exactly that call site.
- **Profiler / Extended Events**: the comment appears in the captured
  statement text, so a filter on the tag isolates one feature's queries.
- **Logs**: EF Core command logging already shows the SQL, and the tag
  makes log lines greppable by feature name.

This is far more reliable than matching on table names, since several
features usually query the same tables with similar shapes.

## Effect on the plan cache

Tags change the SQL text, so a tagged query and the same query with a
different tag are different entries in the database plan cache. That is
normally harmless: each call site keeps one stable tag, so each gets one
cached plan. The danger is generating a *new* tag per execution, for
example embedding a timestamp or a random id. That floods the plan cache
with single-use plans and forces recompilation every time. Keep tags
static per call site.

Tags do not change query semantics: results, ordering, and the chosen
plan for a given text are unaffected by the comment itself.

## Pitfalls

- **Sensitive data in tags**: tags are stored in Query Store, profiler
  traces, and logs, often with wider access than the data itself. Never
  put customer names, emails, tokens, or other personal data in a tag.
  A feature or method name is enough.
- **Dynamic tags**: interpolating ids or dates into the tag defeats plan
  caching, as described above. Parameter values already appear as
  parameters; the tag does not need them.
- **Tags on composed queries**: a tag applied to a query that is later
  used as a subquery still appears, which is fine, but tag the outermost
  query you actually execute for clearest tracing.
- **Raw SQL**: `FromSqlRaw` does not add tags automatically; include your
  own comment in the SQL string if you want the same traceability.

## Key Takeaways

- `TagWith` / `TagWithCallSite` embed a comment in generated SQL that
  maps a database query back to application code.
- The comment is searchable in Query Store, Profiler, and logs.
- Keep tags static and free of sensitive data; dynamic tags pollute the
  plan cache.
