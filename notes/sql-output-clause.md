# The OUTPUT Clause in SQL Server

A DML statement changes rows and then discards the details of
what it changed — unless you ask for them. The `OUTPUT` clause
captures the before and after image of every affected row, in
the same statement, with no extra round trip and no race with
concurrent writers.

## Capturing Inserted and Deleted Rows

`OUTPUT` exposes the same two pseudo-tables as triggers:
`inserted` (new values) and `deleted` (old values). Which one is
valid depends on the statement: `INSERT` has only `inserted`,
`DELETE` has only `deleted`, `UPDATE` has both, and `MERGE`
has both plus `$action`.

```sql
-- Capture the identity values of the rows just inserted.
INSERT INTO Sales.Orders (CustomerId, OrderDate, TotalAmount)
OUTPUT inserted.OrderId, inserted.CustomerId, inserted.TotalAmount
VALUES (42, '2026-12-08', 249.99),
       (42, '2026-12-08', 59.50);
```

The result set is the direct output of the statement:

```
OrderId  CustomerId  TotalAmount
-------  ----------  -----------
101      42          249.99
102      42          59.50
```

This replaces the older `SCOPE_IDENTITY()` pattern, and unlike
`SCOPE_IDENTITY()` it works correctly for multi-row inserts —
it returns one row per inserted row, not just the last identity.

For an update, both images are available side by side:

```sql
UPDATE Sales.Products
SET UnitPrice = UnitPrice * 1.10
OUTPUT deleted.ProductId,
       deleted.UnitPrice AS OldPrice,
       inserted.UnitPrice AS NewPrice
WHERE CategoryId = 3;
```

```
ProductId  OldPrice  NewPrice
---------  --------  --------
5          12.00     13.20
6          25.00     27.50
9          8.00      8.80
```

## OUTPUT INTO

Appending `INTO` sends the captured rows into a table instead of
to the client. The target must exist first, and its columns must
match the `OUTPUT` list in number and type.

```sql
-- Archive every row before it is deleted.
DELETE FROM Sales.Orders
OUTPUT deleted.OrderId, deleted.CustomerId,
       deleted.OrderDate, deleted.TotalAmount,
       SYSUTCDATETIME() AS ArchivedAt
INTO Sales.OrdersArchive
WHERE OrderDate < '2024-01-01';
```

The delete and the archive happen in one statement and one
transaction: if either fails, both roll back. That atomicity is
the main advantage over doing a `SELECT` into the archive first
and then a separate `DELETE`, where rows inserted between the
two steps can be missed or rows deleted between them can be lost.

## Auditing Pattern

`OUTPUT INTO` is the standard lightweight audit pattern for
price and status changes — far simpler than a trigger, and it
only audits the statements that explicitly ask for it.

```sql
CREATE TABLE Audit.PriceChanges (
    PriceChangeId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    OldPrice DECIMAL(10,2) NOT NULL,
    NewPrice DECIMAL(10,2) NOT NULL,
    ChangedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

UPDATE Sales.Products
SET UnitPrice = 15.00
OUTPUT inserted.ProductId,
       deleted.UnitPrice,
       inserted.UnitPrice,
       SYSUTCDATETIME()
INTO Audit.PriceChanges (ProductId, OldPrice, NewPrice, ChangedAt)
WHERE ProductId = 5;
```

After this statement, `Audit.PriceChanges` holds one row:

```
PriceChangeId  ProductId  OldPrice  NewPrice  ChangedAt
-------------  ---------  --------  --------  -------------------
1              5          12.00     15.00     2026-12-08 14:32:10
```

To audit *every* change rather than selected statements, use an
`AFTER` trigger instead — `OUTPUT` only fires where it is
written.

## Worked Example

A nightly job moves completed orders to a history table and
reports how many rows it moved, in a single statement:

```sql
DECLARE @Moved TABLE (OrderId INT, TotalAmount DECIMAL(10,2));

DELETE FROM Sales.Orders
OUTPUT deleted.OrderId, deleted.TotalAmount
INTO @Moved
WHERE Status = 'Completed' AND OrderDate < '2026-01-01';

INSERT INTO Sales.OrdersHistory (OrderId, TotalAmount, MovedAt)
SELECT OrderId, TotalAmount, SYSUTCDATETIME() FROM @Moved;

SELECT COUNT(*) AS RowsMoved, SUM(TotalAmount) AS TotalMoved
FROM @Moved;
```

If `@Moved` ends up holding 1,240 rows totalling 318,450.75, the
final `SELECT` reports exactly that — the count and the sum come
from the same rows that were deleted, so they cannot drift from
reality. A table variable is the usual target for `OUTPUT INTO`
when the captured rows are only needed inside the batch.

## Limits

- `OUTPUT` cannot reference columns of a table that is not the
  target of the statement, except through the `inserted` /
  `deleted` pseudo-tables.
- The `INTO` target cannot be a table with a trigger that would
  fire on the insert, and it cannot be a remote table.
- `OUTPUT` is not allowed in a statement that also uses a
  `TOP` clause with a variable in some older compatibility
  levels, and it cannot be used with `INSERT ... EXEC`.
- For `MERGE`, use `$action` to distinguish `INSERT`, `UPDATE`,
  and `DELETE` rows in the output.

## Key Takeaways

- `OUTPUT` returns the before (`deleted`) and after
  (`inserted`) image of every row a DML statement touches, in
  the same statement.
- It replaces `SCOPE_IDENTITY()` for multi-row inserts, because
  it returns one row per inserted row.
- `OUTPUT INTO` archives or audits atomically with the change:
  the capture and the modification share one transaction.
- The worked example deletes completed orders into a table
  variable and reports the exact count and total moved — 1,240
  rows and 318,450.75 — with no drift between the two.
- `OUTPUT` audits only the statements that include it; use a
  trigger when every change must be captured.
