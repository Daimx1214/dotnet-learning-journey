# EF Core Inheritance: TPH, TPT, and TPC

Entity Framework Core maps a C# inheritance hierarchy to relational tables in three ways. The choice changes the table layout, the SQL EF generates, and the cost of common queries — and it is hard to change later, so pick deliberately at design time.

```csharp
public abstract class Payment
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
}

public sealed class CardPayment : Payment
{
    public string CardLast4 { get; set; } = "";
    public string CardBrand { get; set; } = "";
}

public sealed class BankPayment : Payment
{
    public string Iban { get; set; } = "";
    public string BankName { get; set; } = "";
}
```

## TPH — Table Per Hierarchy (the Default)

One table for the whole hierarchy, with a **discriminator** column naming the concrete type and nullable columns for every subtype's properties.

```csharp
// Default behaviour — no configuration needed, but explicit is better:
modelBuilder.Entity<Payment>()
    .HasDiscriminator<string>("PaymentType")
    .HasValue<CardPayment>("Card")
    .HasValue<BankPayment>("Bank");
```

Resulting table: `Payments(Id, Amount, PaidAt, PaymentType, CardLast4, CardBrand, Iban, BankName)`. A card payment row has `NULL` in `Iban`/`BankName`; a bank payment row has `NULL` in the card columns.

Querying is a single-table scan with a discriminator filter:

```sql
SELECT Id, Amount, PaidAt, PaymentType, CardLast4, CardBrand, Iban, BankName
FROM Payments
WHERE PaymentType = 'Card';
```

**Pros:** one table, no joins, fastest reads, simplest migrations. **Cons:** many nullable columns, no `NOT NULL` enforcement on subtype properties, and the table widens as the hierarchy grows.

## TPT — Table Per Type

One table per type, joined on the shared key. The base table holds the common columns; each subtype table holds only its own columns plus the key as both PK and FK.

```csharp
modelBuilder.Entity<Payment>().ToTable("Payments");
modelBuilder.Entity<CardPayment>().ToTable("CardPayments");
modelBuilder.Entity<BankPayment>().ToTable("BankPayments");
```

Querying the base type joins every subtype table to reconstruct rows:

```sql
SELECT p.Id, p.Amount, p.PaidAt, c.CardLast4, c.CardBrand, b.Iban, b.BankName
FROM Payments AS p
LEFT JOIN CardPayments AS c ON c.Id = p.Id
LEFT JOIN BankPayments AS b ON b.Id = p.Id;
```

**Pros:** clean, normalized schema; subtype columns can be `NOT NULL`; no wasted space. **Cons:** every polymorphic query is a multi-way `LEFT JOIN`, which gets slow as the hierarchy grows — this is why TPT is rarely the right pick for read-heavy workloads.

## TPC — Table Per Concrete Type

One table per concrete type, each containing all columns (base + own). There is no table for the abstract base.

```csharp
modelBuilder.Entity<Payment>().UseTpcMappingStrategy();
modelBuilder.Entity<CardPayment>().ToTable("CardPayments");
modelBuilder.Entity<BankPayment>().ToTable("BankPayments");
```

Querying the base type is a `UNION ALL` over the concrete tables:

```sql
SELECT Id, Amount, PaidAt, CardLast4, CardBrand, NULL AS Iban, NULL AS BankName
FROM CardPayments
UNION ALL
SELECT Id, Amount, PaidAt, NULL, NULL, Iban, BankName
FROM BankPayments;
```

**Pros:** each concrete table is self-contained and fast to query on its own; subtype columns can be `NOT NULL`. **Cons:** polymorphic queries union every table; the key must be unique across all tables, so EF uses a sequence (or GUIDs) for `Id` instead of per-table identity columns.

## When to Pick Each

| Strategy | Best when |
|----------|-----------|
| TPH | The default. Few subtypes, queries usually filter to one type, and nullable columns are acceptable. |
| TPT | The schema must be strictly normalized or subtype columns must be `NOT NULL`, and polymorphic reads are rare. |
| TPC | Each concrete type is queried on its own most of the time, and the hierarchy is deep or wide. |

## Migration Impact

Switching strategies after data exists is a manual migration: you must create the new tables, copy rows, and drop the old ones — EF Core will not do it for you automatically. Adding a new subtype to TPH is a cheap migration (add nullable columns); adding one to TPT/TPC creates a new table. Keep hierarchies shallow: a hierarchy deeper than two or three levels is usually a sign the model wants composition instead of inheritance.

## Key Takeaways

- TPH is the EF Core default: one table, a discriminator column, nullable subtype columns, and the fastest polymorphic reads.
- TPT normalizes into one table per type with joins on every polymorphic query — clean schema, slow reads.
- TPC gives each concrete type its own complete table; single-type queries are fast but base-type queries are a `UNION ALL` and keys need a shared sequence.
- Discriminator values are configurable with `HasDiscriminator` / `HasValue`; choose short stable strings, not type names that change on refactor.
- Pick the strategy at design time — changing it later is a hand-written data migration, not an automatic one.
