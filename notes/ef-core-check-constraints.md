# EF Core Check Constraints

A **check constraint** is a rule the database enforces on every row:
`Price >= 0`, `EndDate >= StartDate`, `Status IN ('Draft','Published')`.
Unlike application-side validation, a check constraint cannot be bypassed
by a buggy API call, a bulk import, or another application sharing the
same database. EF Core lets you declare one in the model and have it
created by migrations.

## Declaring a Check Constraint

`HasCheckConstraint` takes a name and a SQL predicate. The predicate is
raw SQL for the target provider — EF Core passes it through unchanged.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Order>()
        .HasCheckConstraint("CK_Order_Total_NonNegative", "[Total] >= 0");

    modelBuilder.Entity<Order>()
        .HasCheckConstraint("CK_Order_Dates", "[EndDate] >= [StartDate]");

    modelBuilder.Entity<Product>()
        .HasCheckConstraint("CK_Product_Price_Range",
            "[Price] > 0 AND [Price] < 1000000");
}
```

The migration then contains a `CreateCheckConstraint` call, and the
constraint appears in the database:

```sql
ALTER TABLE [Orders] ADD CONSTRAINT [CK_Order_Total_NonNegative]
    CHECK ([Total] >= 0);
```

A single entity type can carry several check constraints, and the same
constraint name must not be reused on different tables.

## What Happens on Violation

When an insert or update breaks a check constraint, SQL Server rejects
the statement with error 547 ("The INSERT statement conflicted with the
CHECK constraint"). EF Core surfaces it as a `DbUpdateException` wrapping
a `SqlException` — the `SaveChanges` call fails, nothing is written, and
the change tracker keeps the offending entity in its modified state.

```csharp
var order = new Order { Total = -50, StartDate = DateTime.Today,
                        EndDate = DateTime.Today };
db.Orders.Add(order);
try
{
    await db.SaveChangesAsync();
}
catch (DbUpdateException ex) when
    (ex.InnerException is SqlException sql && sql.Number == 547)
{
    // Check-constraint (or FK) violation: tell the caller the data is invalid.
    Console.WriteLine($"Rejected by the database: {sql.Message}");
}
```

That round-trip to the database is the price of the guarantee: the check
runs only when the statement executes, not when the entity is built.

## Check Constraints vs Validation

Both have a place, and they solve different problems:

- **Validation** (`[Range]`, `FluentValidation`, `IValidatableObject`)
  runs in the application before the database is touched. It gives fast,
  friendly error messages and can express rules the database cannot
  (call an external service, check a file exists).
- **Check constraints** run in the database on every write, from every
  client. They are the last line of defence for data integrity, and they
  protect against every writer, not just your code.

The right design is both: validate early for a good user experience, and
keep the constraint as the backstop so bad data can never land in the
table. Never rely on a check constraint as your only validation — its
error message is a SQL error, not something to show a user.

```csharp
public class Order
{
    public int Id { get; set; }

    [Range(0, double.MaxValue)] // friendly, early validation
    public decimal Total { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
// Plus HasCheckConstraint("CK_Order_Total_NonNegative", "[Total] >= 0")
// as the database backstop for the same rule.
```

## When to Use Them — and When Not To

Good fits for a check constraint:

- **Ranges and signs:** `Price > 0`, `Quantity >= 0`, `Discount BETWEEN 0 AND 100`.
- **Enumerations stored as strings or ints:** `Status IN ('Draft','Sent','Paid')`.
- **Cross-column rules:** `EndDate >= StartDate`, `MinPrice <= MaxPrice`.
- **Either/or rules:** `Email IS NOT NULL OR Phone IS NOT NULL`.

Poor fits — keep these in application code:

- Rules that need another table (use a foreign key or a trigger instead;
  a check constraint cannot query other tables).
- Rules that need a function call with side effects or non-deterministic
  results (`GETDATE()` is allowed, but comparing against "now" makes
  old rows fail when the constraint is re-validated).
- Rules whose error message the user must see — surface those through
  validation, not a 547 error.
- Very long predicates: they are hard to read in migrations and harder
  to debug when they fire.

## Worked Example: A Discount That Must Stay Sane

A product has a list price and a discount percentage. The discount must
be between 0 and 100, and the discounted price must stay positive:

```csharp
modelBuilder.Entity<Product>()
    .HasCheckConstraint("CK_Product_Discount_Range",
        "[DiscountPercent] >= 0 AND [DiscountPercent] <= 100");

modelBuilder.Entity<Product>()
    .HasCheckConstraint("CK_Product_Price_Positive", "[Price] > 0");
```

Test the behaviour with three rows:

| Price | DiscountPercent | Result |
|-------|----------------|--------|
| 100 | 20 | Accepted: 20 is inside 0–100, price is positive |
| 100 | 120 | Rejected: 120 > 100 violates `CK_Product_Discount_Range` |
| -5 | 10 | Rejected: -5 violates `CK_Product_Price_Positive` |

The second row fails even though the application never validated it —
the database caught what the code missed.

## Key Takeaways

- `HasCheckConstraint(name, sql)` declares a database rule that no
  writer can bypass, and migrations create it for you.
- Violations surface as error 547 inside a `DbUpdateException` at
  `SaveChanges` time — nothing is written, and the error message is a
  SQL error, not a user-facing message.
- Use validation for friendly early errors and check constraints as the
  integrity backstop; the two complement each other, they do not replace
  each other.
- Check constraints are best for ranges, signs, enumerations and
  cross-column rules on a single row.
- They cannot reference other tables, and they should not be the only
  place a user-visible rule lives.
- Keep predicates short and give every constraint a clear name such as
  `CK_Order_Total_NonNegative` — you will read it in error logs.
