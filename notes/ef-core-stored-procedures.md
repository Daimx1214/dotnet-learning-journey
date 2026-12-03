# Stored Procedures in EF Core

## Why Use Stored Procedures

Stored procedures make sense when a query is easier to express in SQL than in LINQ, when a DBA owns the SQL, when you need set-based updates that touch many rows, or when legacy databases already expose logic as procedures. EF Core does not require you to give up procedures: you can call them and map their results to entities or to keyless result types, and you can run them inside the same transaction as your normal `SaveChanges` work.

## Querying with FromSqlRaw and FromSqlInterpolated

Use `FromSqlRaw` when the SQL is a fixed string with parameters supplied separately, and `FromSqlInterpolated` when you want to write the parameters inline. With the interpolated form, EF Core turns each interpolated value into a parameter automatically, so it is not string concatenation and it is not vulnerable to SQL injection.

```csharp
// Parameterised, safe: {0} becomes a DbParameter, not inline text.
var minPrice = 100m;
var products = await context.Products
    .FromSqlRaw("EXEC dbo.GetProductsAbovePrice @MinPrice = {0}", minPrice)
    .ToListAsync();

// Interpolated form: EF Core parameterises minPrice for you.
var products2 = await context.Products
    .FromSqlInterpolated($"EXEC dbo.GetProductsAbovePrice @MinPrice = {minPrice}")
    .ToListAsync();
```

Rules that catch people out: the SQL must return columns that match the entity's properties by name, the query must be composable only if the procedure returns a single result set, and `FromSql` results are tracked by default unless you add `AsNoTracking()`. Never build SQL by concatenating user input into the string passed to `FromSqlRaw`.

## Executing Non-Query Procedures with ExecuteSqlRaw

For procedures that do not return rows (inserts, updates, deletes, maintenance), use `ExecuteSqlRaw` / `ExecuteSqlInterpolated`. They return the number of rows affected, or `-1` when the procedure does not report a row count.

```csharp
var affected = await context.Database.ExecuteSqlRawAsync(
    "EXEC dbo.ArchiveOrdersBefore @Cutoff = {0}",
    new DateTime(2025, 1, 1));

// Interpolated form.
var affected2 = await context.Database.ExecuteSqlInterpolatedAsync(
    $"EXEC dbo.ArchiveOrdersBefore @Cutoff = {new DateTime(2025, 1, 1)}");
```

## Output Parameters and Return Values

An output parameter needs an explicit `SqlParameter` with `Direction = ParameterDirection.Output`. Read its `Value` after the call completes. The same pattern works for a procedure's integer return value with `ParameterDirection.ReturnValue`.

```csharp
var totalCount = new SqlParameter("@TotalCount", SqlDbType.Int)
{
    Direction = ParameterDirection.Output
};

await context.Database.ExecuteSqlRawAsync(
    "EXEC dbo.GetOrderStats @CustomerId = {0}, @TotalCount = {1} OUTPUT",
    customerId, totalCount);

int count = (int)totalCount.Value;
```

Note that `FromSqlRaw` cannot easily surface output parameters on the same call, because the result set is streamed; use `ExecuteSqlRaw` for the output-parameter call and a separate query for rows, or use raw ADO.NET via `context.Database.GetDbConnection()` when a single call must do both.

## Mapping Result Sets to Keyless Entities

When a procedure returns columns that do not match any entity (a report, an aggregate), map them to a keyless entity type. Keyless types have no primary key, are never tracked, and cannot be inserted or updated through the `DbContext`.

```csharp
public class ProductSalesReport
{
    public string ProductName { get; set; } = string.Empty;
    public int UnitsSold { get; set; }
    public decimal TotalRevenue { get; set; }
}

// In OnModelCreating:
modelBuilder.Entity<ProductSalesReport>().HasNoKey().ToView(null);

// Usage:
var report = await context.Set<ProductSalesReport>()
    .FromSqlInterpolated($"EXEC dbo.GetProductSalesReport @Year = {2026}")
    .ToListAsync();
```

`ToView(null)` tells EF Core the type is not backed by a table or a view, so migrations ignore it. Column names returned by the procedure must match the property names (case-insensitive by default in SQL Server).

## Transactions

A procedure call participates in the ambient transaction if you open one explicitly. This is how you make a procedure and a `SaveChanges` atomic: both either commit or roll back together.

```csharp
await using var transaction = await context.Database.BeginTransactionAsync();
try
{
    await context.Database.ExecuteSqlInterpolatedAsync(
        $"EXEC dbo.ApplyDiscount @OrderId = {orderId}, @Percent = {10}");

    order.Status = "Discounted";
    await context.SaveChangesAsync();

    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

If your procedure itself opens a transaction with `BEGIN TRAN`, keep the nesting in mind: SQL Server counts nested transactions, and a `ROLLBACK` inside the procedure rolls back the outer transaction too. Prefer letting the application own the transaction boundary.

## Key Takeaways

- Use `FromSqlRaw` for parameterised queries and `FromSqlInterpolated` for inline parameters; both parameterise values and are safe from SQL injection when used correctly.
- Use `ExecuteSqlRaw` / `ExecuteSqlInterpolated` for procedures that return no rows, and read output parameters through a `SqlParameter` with `Direction = Output`.
- Map report-style result sets to keyless entity types configured with `HasNoKey()` and `ToView(null)`; they are read-only and never tracked.
- Wrap procedure calls and `SaveChanges` in `BeginTransactionAsync` when they must commit or roll back together, and let the application own the transaction boundary.
- The SQL a procedure returns must match the target type's property names, and `FromSql` results are tracked unless `AsNoTracking()` is used.
