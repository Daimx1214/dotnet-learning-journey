# EF Core Query Tags with TagWith and TagWithCallSite

When a slow query shows up in logs or in SQL Server Profiler, the first
question is always "which line of code produced this SQL?" EF Core query
tags answer it: `TagWith` embeds a comment in the generated SQL, so the
tag travels with the query into logs, profilers, and `sys.dm_exec_sql_text`.

## TagWith: labelling a query

```csharp
var activeOrders = await context.Orders
    .TagWith("OrdersController.List: active orders for dashboard")
    .Where(o => o.Status == OrderStatus.Active)
    .OrderByDescending(o => o.CreatedAt)
    .Take(50)
    .ToListAsync();
```

The generated SQL starts with the tag as a comment:

```sql
-- OrdersController.List: active orders for dashboard

SELECT TOP(50) [o].[Id], [o].[Status], [o].[CreatedAt]
FROM [Orders] AS [o]
WHERE [o].[Status] = 1
ORDER BY [o].[CreatedAt] DESC
```

Tags are only comments — they change nothing about execution or results,
so they are safe to leave in production code.

## TagWithCallSite: the tag writes itself

Writing a tag string by hand on every query is tedious and drifts out of
date when code moves. `TagWithCallSite` generates the tag from the call
site automatically — file path, line number, and member name:

```csharp
var report = await context.Orders
    .TagWithCallSite()
    .Where(o => o.CreatedAt >= startOfMonth)
    .ToListAsync();
```

That produces a comment like:

```sql
-- OrdersController.cs:42 GetMonthlyReport
```

Because the tag is generated at runtime from the real call site, it stays
correct after refactors. It needs no argument, but you can pass one to
add context: `TagWithCallSite("monthly revenue report")`.

## Multiple tags and combining both

A query can carry several tags; they are emitted one per line, in order:

```csharp
var customers = await context.Customers
    .TagWith("Feature: churn-risk report")
    .TagWith("Owner: analytics team")
    .TagWithCallSite()
    .Where(c => c.LastOrderAt < cutoff)
    .ToListAsync();
```

```sql
-- Feature: churn-risk report
-- Owner: analytics team
-- CustomersService.cs:117 GetChurnRiskCustomers
```

Use `TagWith` for stable, meaningful labels (feature name, report name,
owner) and `TagWithCallSite` for the exact location. A good habit is one
`TagWith` describing the why, plus `TagWithCallSite` for the where.

## Reading tags in logs and the profiler

- **EF Core logging**: enable `LogTo` at `Information` level or watch the
  `Microsoft.EntityFrameworkCore.Database.Command` category — the command
  text logged for each query includes the tag comments.
- **SQL Server Profiler / Extended Events**: capture the `sql_batch_completed`
  or `rpc_completed` event; the tag comment appears at the top of the SQL
  text, so filtering on the tag string finds every execution of that query.
- **Query Store / `sys.dm_exec_query_stats`**: join to
  `sys.dm_exec_sql_text` and search the text for the tag to group all
  executions of one application query, even when parameter values differ.

This turns a slow-query investigation from "which of these 40 similar
`SELECT ... FROM Orders` statements is slow?" into a search for one tag.

## Key Takeaways

- `TagWith` adds a SQL comment to a query so it can be identified in logs, Profiler, and Query Store.
- `TagWithCallSite` generates the tag from file, line, and method name, so it never goes stale.
- Tags are comments only; they never change query results or performance.
- Stack multiple tags: a `TagWith` for the feature/owner and a `TagWithCallSite` for the location.
- Tag the queries that matter (reports, dashboards, background jobs) so slow-query triage starts with a search, not a guess.
