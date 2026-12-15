# Left Joins in EF Core: GroupJoin Pattern and the New LeftJoin

"All customers, with their orders if they have any" is a LEFT JOIN. For
years EF Core had no direct LINQ operator for it, so everyone wrote the
`GroupJoin` + `SelectMany` + `DefaultIfEmpty` pattern. EF Core 10 finally
adds first-class `LeftJoin` (and `RightJoin`) operators.

## The Classic Pattern (EF Core 9 and Earlier)

```csharp
var query =
    from c in db.Customers
    join o in db.Orders on c.Id equals o.CustomerId into orders
    from o in orders.DefaultIfEmpty()
    select new { c.Name, OrderId = o == null ? (int?)null : o.Id };
```

`join ... into` is a group join: each customer gets a collection of orders.
Flattening with `DefaultIfEmpty()` produces one row with a null order for
customers who have none — exactly LEFT JOIN semantics. In method syntax the
same thing is `GroupJoin(...).SelectMany(g => g.Orders.DefaultIfEmpty(), ...)`,
which is verbose and easy to get subtly wrong.

## The EF Core 10 Operator

```csharp
var query = db.Customers.LeftJoin(
    db.Orders,
    c => c.Id,
    o => o.CustomerId,
    (c, o) => new { c.Name, OrderId = o == null ? (int?)null : o.Id });
```

**Version requirement:** `LeftJoin`/`RightJoin` require **EF Core 10**
(.NET 10) or later — they do not exist in EF Core 8/9, so on those versions
the GroupJoin pattern above is still the way. Note the result selector's
inner parameter is nullable, which is the whole point: unmatched left rows
arrive with `o == null`, and the compiler forces you to handle it.

## SQL Generated

Both forms translate to the same shape (SQL Server flavour shown):

```sql
SELECT [c].[Name], [o].[Id] AS [OrderId]
FROM [Customers] AS [c]
LEFT JOIN [Orders] AS [o] ON [c].[Id] = [o].[CustomerId]
```

Worked example: with customers Ayesha (2 orders), Bilal (0 orders), and
Chen (1 order), the result is 4 rows — Ayesha twice, Chen once, and Bilal
once with a null `OrderId`. An inner join would return 3 rows and silently
drop Bilal, which is the bug left joins exist to prevent.

## When to Still Use GroupJoin

- **You want the collection, not flattened rows.** "Each customer with their
  order count / list" is a group join (or simply a navigation property with
  `Include`/projection); `LeftJoin` flattens like SQL does.
- **You are on EF Core 9 or earlier**, where `LeftJoin` does not exist.
- **Aggregates per group** read more naturally over the grouped form:
  `orders.Count()`, `orders.Sum(...)` inside the projection.

Also remember navigation properties often remove the join entirely:
`db.Customers.Select(c => new { c.Name, Count = c.Orders.Count() })`
generates a correlated subquery or left join under the hood.

## Pitfalls

- **Filtering after the join turns it inner.** Adding
  `.Where(x => x.OrderId > 100)` drops the null rows, quietly converting
  your left join back to an inner join. Filter the right side before
  joining, or keep nulls explicitly: `x.OrderId == null || x.OrderId > 100`.
- **Null reference in the projection:** forgetting `o == null ? ... : ...`
  throws at runtime for unmatched rows (in client evaluation) or produces
  wrong SQL. The nullable parameter is your reminder.
- **Duplicate rows surprise:** a left join multiplies left rows per match;
  if you expected one row per customer, you wanted GroupJoin/aggregation.

## Key Takeaways

- EF Core 10 adds `LeftJoin`/`RightJoin`; before that, use
  `GroupJoin` + `SelectMany` + `DefaultIfEmpty`.
- Both produce a real SQL `LEFT JOIN`; unmatched left rows get nulls.
- Reach for GroupJoin when you want per-group collections or aggregates,
  and watch post-join filters that silently make the join inner.
