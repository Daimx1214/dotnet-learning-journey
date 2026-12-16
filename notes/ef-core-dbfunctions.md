# EF Core DbFunctions: Calling Database Functions from LINQ

Some queries need functions that exist in the database but not in C# —
pattern matching with `LIKE`, collation control, date arithmetic in SQL.
EF Core exposes these through `EF.Functions`, a set of methods that only have
meaning when translated to SQL. Calling them in plain C# (client evaluation)
throws an exception by design.

## EF.Functions.Like

`string.Contains` translates to a `LIKE` with wildcards, but it cannot express
patterns like "starts with A and ends with Z" or escape rules. `Like` takes
the raw pattern:

```csharp
var products = await db.Products
    .Where(p => EF.Functions.Like(p.Name, "Pro%Max"))
    .ToListAsync();
```

This generates `WHERE [p].[Name] LIKE N'Pro%Max'`. Remember `%` matches any
run of characters and `_` matches exactly one. To search for a literal `%`
typed by a user, escape it and pass an escape character:

```csharp
string pattern = "%" + userInput.Replace("%", "[%]") + "%"; // SQL Server style
var matches = await db.Products
    .Where(p => EF.Functions.Like(p.Name, pattern))
    .ToListAsync();
```

## Collations with EF.Functions.Collate

Whether `"Ali" = "ALI"` is true depends on the column collation. `Collate`
forces a specific one for a single comparison:

```csharp
var user = await db.Users
    .Where(u => EF.Functions.Collate(u.Email, "SQL_Latin1_General_CP1_CS_AS")
                 == email)
    .FirstOrDefaultAsync();
```

The `_CS_` in the name means case-sensitive; `_CI_` would be case-insensitive.
This is useful when the database default is case-insensitive but a lookup
(such as a one-time token) must match exactly.

## Provider-Specific Functions

Each provider adds its own functions. SQL Server offers `DateDiffDay`,
`DateFromParts`, and full-text helpers; they live in the same place:

```csharp
var overdue = await db.Orders
    .Where(o => EF.Functions.DateDiffDay(o.DueDate, DateTime.UtcNow) > 30)
    .ToListAsync();
```

This becomes `DATEDIFF(day, [o].[DueDate], GETUTCDATE()) > 30` and can use an
index far better than pulling rows into memory and subtracting in C#.

## Mapping Your Own Database Function

If the database has a scalar function, map it once and call it like C#:

```csharp
// In OnModelCreating:
modelBuilder.HasDbFunction(typeof(AppDbContext)
        .GetMethod(nameof(DiscountedPrice), new[] { typeof(decimal), typeof(int) })!)
    .HasName("fn_DiscountedPrice");

// Stub that is never executed in C#:
public static decimal DiscountedPrice(decimal price, int percent)
    => throw new NotSupportedException();
```

```csharp
var deals = await db.Products
    .Select(p => new { p.Name, Final = AppDbContext.DiscountedPrice(p.Price, 10) })
    .ToListAsync();
```

EF Core translates the call to `fn_DiscountedPrice([p].[Price], 10)` in SQL.

## Worked Example: Why Translation Matters

Suppose `Products` has 100,000 rows and 40 match `Like(p.Name, "Pro%")`.
Server-side, SQL Server scans an index and returns 40 rows. If the predicate
were evaluated in C# instead, all 100,000 rows would cross the network first —
2,500 times more data for the same answer. `EF.Functions` keeps the work
where the data lives.

## Common Pitfalls

- Calling `EF.Functions.*` outside a query; it throws at runtime.
- Forgetting that `Like` patterns treat `%` and `_` as wildcards, so raw user
  input must be escaped.
- Using a provider-specific function (e.g. `DateDiffDay`) and then switching
  providers; the query will fail to translate.
- Assuming `Collate` names are portable — they are database-specific strings.
- Wrapping an indexed column in a function, which can prevent index seeks.

## Key Takeaways

- `EF.Functions` exposes SQL-only functions inside LINQ queries.
- `Like` gives full pattern control; escape user input before embedding it.
- `Collate` overrides comparison rules for a single predicate.
- `HasDbFunction` maps your own SQL functions to C# method stubs.
- Server-side translation avoids hauling whole tables into memory.
