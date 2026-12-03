# rowversion and Optimistic Concurrency in SQL Server

## What rowversion Is

`rowversion` (the modern name for the deprecated `timestamp` type) is an 8-byte binary value that SQL Server increments automatically every time a row is inserted or updated. You never set it yourself and it is not a date or time — it is a database-wide counter. Two rows updated in the same transaction get different values, and each update to the same row produces a strictly larger value, so it works as a reliable "has this row changed since I read it?" marker.

```sql
CREATE TABLE Products (
    ProductId INT PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Price DECIMAL(10, 2) NOT NULL,
    RowVersion rowversion NOT NULL
);
```

## Worked Numeric Example

Insert a row and read its `rowversion`, then update the row twice and watch the value grow. The exact hex values are illustrative — the counter depends on database activity — but the pattern (strictly increasing on every update) is guaranteed:

```sql
INSERT INTO Products (ProductId, Name, Price) VALUES (1, N'Keyboard', 49.99);
SELECT ProductId, Price, RowVersion FROM Products WHERE ProductId = 1;
-- ProductId 1, Price 49.99, RowVersion 0x00000000000007D1

UPDATE Products SET Price = 54.99 WHERE ProductId = 1;
SELECT RowVersion FROM Products WHERE ProductId = 1;
-- 0x00000000000007D2  (increased by 1)

UPDATE Products SET Price = 59.99 WHERE ProductId = 1;
SELECT RowVersion FROM Products WHERE ProductId = 1;
-- 0x00000000000007D3  (increased by 1 again)
```

Each `UPDATE` bumps the counter by exactly one per row version step in this sequence, and no statement can write a smaller value afterwards. That monotonicity is what makes the optimistic concurrency check sound.

## Optimistic Concurrency Pattern

The pattern is: read the row (including its `rowversion`), let the user edit, then update with a `WHERE` clause that includes the original `rowversion`. If another session changed the row in between, the `rowversion` no longer matches, zero rows are affected, and the application knows a conflict happened — without holding any lock during the edit.

```sql
-- Session A reads RowVersion 0x00000000000007D1.
-- Session B updates the price; RowVersion becomes 0x00000000000007D2.
-- Session A now tries to save with the stale version:
UPDATE Products SET Price = 64.99
WHERE ProductId = 1 AND RowVersion = 0x00000000000007D1;
-- 0 rows affected: the row changed underneath Session A.
```

## EF Core: IsRowVersion and Concurrency Tokens

In EF Core, mark the property with `IsRowVersion()` (or `[Timestamp]`) and it becomes a concurrency token automatically. EF Core includes the original value in the `UPDATE`'s `WHERE` clause and throws when zero rows are affected:

```csharp
public sealed class Product
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Product>()
        .Property(p => p.RowVersion)
        .IsRowVersion();
}
```

## Handling DbUpdateConcurrencyException

When a conflict is detected, EF Core throws `DbUpdateConcurrencyException`. The entry's `GetDatabaseValuesAsync()` returns the current database row, so you can show the user both versions and let them choose, or retry with fresh data:

```csharp
try
{
    await db.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException ex)
{
    foreach (var entry in ex.Entries)
    {
        var databaseValues = await entry.GetDatabaseValuesAsync();
        var databaseProduct = (Product)databaseValues!.ToObject();
        Console.WriteLine($"Conflict on Product {databaseProduct.ProductId}: " +
                          $"database price is {databaseProduct.Price}, your edit was rejected.");
        entry.Reload(); // or apply a client-wins / store-wins merge policy
    }
}
```

Common policies are **client wins** (overwrite with the user's values), **store wins** (discard the user's edit), and **merge** (keep non-conflicting fields, ask about the rest). Pick one per screen and document it; silent client-wins is the most common source of lost-update bugs.

## Key Takeaways

- `rowversion` is an 8-byte auto-incrementing binary counter, not a timestamp; it grows on every update to the row.
- Optimistic concurrency reads the version, then updates with `WHERE RowVersion = <original>`; zero rows affected means a conflict, with no locks held while editing.
- In EF Core, `IsRowVersion()` / `[Timestamp]` makes the column a concurrency token automatically.
- `DbUpdateConcurrencyException` signals the conflict; `GetDatabaseValuesAsync()` gives the current database row for a merge decision.
- Choose an explicit conflict policy (client wins, store wins, or merge) instead of silently overwriting.
