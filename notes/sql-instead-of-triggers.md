# INSTEAD OF Triggers in SQL Server

An `AFTER` trigger fires after a DML statement has already
changed the table. An `INSTEAD OF` trigger fires **in place of**
the statement: the original `INSERT`, `UPDATE`, or `DELETE`
never executes, and the trigger decides what actually happens.
That makes it the tool for the two cases `AFTER` cannot handle:
making a view updatable, and intercepting a DML statement to
rewrite it.

## Updatable Views

A view that joins two tables is not updatable by default — SQL
Server cannot know which base table an inserted row belongs to.
An `INSTEAD OF INSERT` trigger on the view splits the row
itself.

```sql
CREATE VIEW Sales.OrderSummary AS
SELECT o.OrderId, o.OrderDate, c.CustomerName, o.TotalAmount
FROM Sales.Orders o
JOIN Sales.Customers c ON c.CustomerId = o.CustomerId;
GO

CREATE TRIGGER trg_OrderSummary_Insert
ON Sales.OrderSummary
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- The view's CustomerName is resolved to a real CustomerId;
    -- the Orders row is inserted from the trigger, not by the view.
    INSERT INTO Sales.Orders (OrderDate, CustomerId, TotalAmount)
    SELECT i.OrderDate, c.CustomerId, i.TotalAmount
    FROM inserted i
    JOIN Sales.Customers c ON c.CustomerName = i.CustomerName;
END;
GO

-- This now works, even though the view joins two tables.
INSERT INTO Sales.OrderSummary (OrderDate, CustomerName, TotalAmount)
VALUES ('2026-12-08', 'Acme Trading', 249.99);
```

The caller inserts against the view; the trigger inserts against
the real table. Without the trigger, the same statement fails
with "View is not updatable because the modification affects
multiple base tables".

## DML Interception

`INSTEAD OF` triggers can also sit on a table and rewrite a
statement before it lands. A common use is a soft delete: the
application issues a plain `DELETE`, and the trigger turns it
into an `UPDATE` that sets `IsDeleted = 1`.

```sql
CREATE TRIGGER trg_Products_SoftDelete
ON Sales.Products
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE p
    SET p.IsDeleted = 1, p.DeletedAt = SYSUTCDATETIME()
    FROM Sales.Products p
    JOIN deleted d ON d.ProductId = p.ProductId;
END;
GO

-- The row is not removed; IsDeleted becomes 1.
DELETE FROM Sales.Products WHERE ProductId = 17;
```

This keeps the application's delete code unchanged while the
data stays recoverable. The trade-off is invisibility: anyone
reading the application code assumes the row is gone, so the
pattern must be documented loudly.

## The inserted and deleted Tables

Every DML trigger gets two pseudo-tables. For `INSTEAD OF`:

- `inserted` holds the rows the statement **would** insert (for
  `INSERT` and `UPDATE`, the new values).
- `deleted` holds the rows the statement **would** delete (for
  `DELETE` and `UPDATE`, the old values).

In an `INSTEAD OF` trigger the base table has **not** been
modified yet, so the trigger must perform the actual change
itself if the change should happen at all. A trigger that does
nothing silently swallows the statement — a useful guard, and a
nasty bug when accidental. `inserted` and `deleted` can contain
many rows: always write set-based logic, never assume one row.

## Worked Example

An audit requirement says every price change must be logged, but
the price update must also be rejected if the new price is below
cost. One trigger does both:

```sql
CREATE TRIGGER trg_Products_PriceGuard
ON Sales.Products
INSTEAD OF UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Reject any row whose new price is below its cost.
    IF EXISTS (
        SELECT 1 FROM inserted i
        JOIN Sales.Products p ON p.ProductId = i.ProductId
        WHERE i.UnitPrice < p.CostPrice
    )
    BEGIN
        RAISERROR('UnitPrice cannot be below CostPrice.', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- Apply the update, then log the old and new prices.
    UPDATE p
    SET p.UnitPrice = i.UnitPrice
    FROM Sales.Products p
    JOIN inserted i ON i.ProductId = p.ProductId;

    INSERT INTO Audit.PriceChanges (ProductId, OldPrice, NewPrice, ChangedAt)
    SELECT d.ProductId, d.UnitPrice, i.UnitPrice, SYSUTCDATETIME()
    FROM inserted i
    JOIN deleted d ON d.ProductId = i.ProductId
    WHERE d.UnitPrice <> i.UnitPrice;
END;
GO

-- Price 12.00 -> 15.00, cost 10.00: succeeds and logs one audit row.
UPDATE Sales.Products SET UnitPrice = 15.00 WHERE ProductId = 5;

-- Price 15.00 -> 9.00, cost 10.00: rejected, no change, no audit row.
UPDATE Sales.Products SET UnitPrice = 9.00 WHERE ProductId = 5;
```

## Limits

- A table can have only one `INSTEAD OF` trigger per DML
  operation (one for `INSERT`, one for `UPDATE`, one for
  `DELETE`).
- `INSTEAD OF` triggers cannot be used on tables with a
  `FOREIGN KEY` that has `ON DELETE CASCADE` or `ON UPDATE
  CASCADE` for that operation.
- They do not fire for `TRUNCATE TABLE`, and they cannot be
  defined on a table that is the target of a `MERGE` with
  `INSTEAD OF` semantics on the same operation.
- Because the statement never runs, constraints and defaults
  on the base table do not fire unless the trigger's own code
  reproduces them — an `INSTEAD OF INSERT` that omits a column
  does not get its default value unless the trigger inserts it.

## Key Takeaways

- An `INSTEAD OF` trigger replaces the DML statement: the
  original change never runs unless the trigger performs it.
- It makes multi-table views updatable by splitting the write
  across the base tables inside the trigger.
- It can intercept a `DELETE` and turn it into a soft delete,
  keeping application code unchanged.
- `inserted` holds the would-be new rows and `deleted` the
  would-be old rows; the base table is untouched when the
  trigger runs.
- Always write set-based logic for `inserted`/`deleted`, and
  remember a trigger that does nothing silently swallows the
  statement.
- In the worked example, a price below cost is rejected with
  `RAISERROR` and a rollback, while a valid price change is
  applied and logged to `Audit.PriceChanges`.
