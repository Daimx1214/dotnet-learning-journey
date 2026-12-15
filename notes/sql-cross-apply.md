# SQL CROSS APPLY and OUTER APPLY

A regular `JOIN` combines two tables, but the right side cannot reference
columns from the left side row by row. `APPLY` removes that restriction:
the right side is a table expression evaluated once for each left row,
with that row's columns available as inputs. It is SQL Server's (and the
standard's `LATERAL`) way to run a correlated subquery or table-valued
function per row.

## CROSS APPLY vs OUTER APPLY vs JOIN

- `CROSS APPLY`: like an inner join. Left rows whose right side returns
  no rows disappear from the result.
- `OUTER APPLY`: like a left join. Left rows are kept, with `NULL`s for
  the right-side columns when nothing matches.
- Plain `JOIN`: both sides are independent; correlation is only possible
  through the `ON` condition, and constructs like `TOP (n)` per group
  cannot be expressed.

## Top-N per group: the classic pattern

"Latest 2 orders per customer" is awkward with joins but natural with
`APPLY`, because `TOP` is evaluated per customer:

```sql
SELECT c.CustomerId, c.Name, o.OrderId, o.OrderDate, o.Total
FROM Customers AS c
CROSS APPLY (
    SELECT TOP (2) OrderId, OrderDate, Total
    FROM Orders
    WHERE CustomerId = c.CustomerId
    ORDER BY OrderDate DESC, OrderId DESC
) AS o
ORDER BY c.CustomerId, o.OrderDate DESC;
```

Worked example shape: customer 1 has orders on Jan 1, Jan 3, Jan 5;
customer 2 has one order on Jan 2; customer 3 has none.

- Customer 1 contributes 2 rows (Jan 5 and Jan 3; Jan 1 is cut).
- Customer 2 contributes 1 row.
- Customer 3 contributes 0 rows with `CROSS APPLY`, or 1 row with
  `NULL` order columns if you switch to `OUTER APPLY`.

So `CROSS APPLY` returns 3 rows here, `OUTER APPLY` returns 4. Choosing
between them is exactly the inner-vs-left join decision. The tiebreaker
`OrderId DESC` makes "latest" deterministic when dates tie.

## Table-valued functions per row

`APPLY` is also how you call a table-valued function with a column as
its argument, something a `JOIN` cannot do:

```sql
SELECT c.CustomerId, s.Segment, s.Score
FROM Customers AS c
CROSS APPLY dbo.GetCustomerSegments(c.CustomerId) AS s;
```

The function runs once per customer and can return zero, one, or many
rows each time. The same applies to inline expressions, such as splitting
a delimited column with `STRING_SPLIT`:

```sql
SELECT p.ProductId, t.value AS Tag
FROM Products AS p
CROSS APPLY STRING_SPLIT(p.Tags, ',') AS t;
```

## Performance caution

Conceptually, `APPLY` is a loop: the right side executes per left row.
The optimizer can sometimes transform it into a join, but often it really
does run per row, so cost scales with the left side's row count.

- Ensure the correlated lookup is indexed: for the top-2 query, an index
  on `Orders (CustomerId, OrderDate DESC)` including `Total` turns each
  per-customer lookup into a small seek instead of a scan.
- Filter the left side first; applying against a million-row table with
  an unindexed right side is a million scans.
- For simple equality matching, a plain `JOIN` (or a window function
  with `ROW_NUMBER()` for top-N) may give the optimizer more freedom.
  Compare actual execution plans rather than assuming.

## Pitfalls

- Using `CROSS APPLY` when some left rows legitimately have no match,
  silently dropping them; that is what `OUTER APPLY` is for.
- Forgetting `ORDER BY` inside a `TOP` subquery, making "latest"
  arbitrary.
- Hiding expensive scalar logic in a table-valued function and applying
  it to a huge table without checking the plan.

## Key Takeaways

- `APPLY` evaluates a correlated table expression per left row;
  `CROSS` drops non-matches, `OUTER` keeps them with `NULL`s.
- Top-N-per-group and per-row table-valued functions are its signature
  uses.
- It behaves like a loop, so index the correlated lookup and check plans.
