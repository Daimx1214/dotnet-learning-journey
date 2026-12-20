# EF Core Default Values

Database default values fill in a column when an insert does not supply
one — a creation timestamp, an initial status, a starting balance. EF Core
supports them through `HasDefaultValue` and `HasDefaultValueSql`, but there
is a classic pitfall: EF Core decides whether to send a value by comparing
it against the CLR default, which makes `0` and `false` ambiguous.

## Two Ways to Configure a Default

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Order>(entity =>
    {
        // Constant default
        entity.Property(o => o.Status)
              .HasDefaultValue(OrderStatus.Pending);

        // SQL expression default, evaluated by the database
        entity.Property(o => o.CreatedAt)
              .HasDefaultValueSql("SYSUTCDATETIME()");
    });
}
```

`HasDefaultValue` takes a CLR constant that EF Core embeds in the migration
as a literal. `HasDefaultValueSql` takes a raw SQL expression, which is
what you need for functions like `SYSUTCDATETIME()` (SQL Server) or
`now()` (PostgreSQL), or sequence calls such as
`NEXT VALUE FOR OrderNumbers`. The SQL is provider-specific, so it ties
that part of the model to one database engine.

## How EF Core Decides to Use the Default

Configuring a default marks the property as `ValueGeneratedOnAdd`. During
insert, EF Core applies this rule: if the property still holds the CLR
default value for its type, EF Core omits the column from the `INSERT` and
lets the database default apply, then reads the generated value back.

That rule creates the sentinel pitfall:

- For an `int` property with `HasDefaultValue(100)`, a new entity has
  `Quantity == 0`, which equals the CLR default, so EF Core omits it and
  the database stores 100. Good.
- But if your code deliberately sets `Quantity = 0`, EF Core cannot tell
  that apart from "not set" — it still omits the column, and 100 is stored
  instead of the 0 you asked for. The same applies to `false` for `bool`
  and `null` for reference types.

## Working Around the Sentinel Problem

Several options, depending on the situation:

1. **Nullable property:** make the CLR type `int?`. Then `null` means "use
   the database default" and `0` is a real value EF Core will send. This is
   the cleanest fix when the column allows nulls during insert.
2. **Set the value in code:** initialize the property in the constructor or
   property initializer (`public int Quantity { get; set; } = 100;`) and
   skip the database default entirely. Simple, but other writers to the
   database do not get the default.
3. **Sentinel value configuration:** EF Core lets you declare which value
   counts as "unset" via `HasSentinel` on the property builder in newer
   versions, so a value like `-1` triggers the default while `0` is sent
   normally.

Also note the read-back: because the property is `ValueGeneratedOnAdd`, EF
Core retrieves the database-generated value after insert, so your entity
shows the default that was applied rather than the CLR default you started
with.

## Defaults vs Value Generators

Defaults are evaluated by the database. If the value should be produced by
your application instead — a new `Guid`, a timestamp from an injected
clock — use a client-side value generator (`HasValueGenerator`) or simply
assign it in code. And remember a database default only fires on insert;
it does nothing on update. For "last modified" columns you need an update
trigger, a computed column, or application code in `SaveChanges`.

## Key Takeaways

- `HasDefaultValue` sets a constant default; `HasDefaultValueSql` sets a
  database-evaluated expression like `SYSUTCDATETIME()`.
- Configuring a default implies `ValueGeneratedOnAdd`: EF Core omits the
  column when the property equals its CLR default and reads the result back.
- The sentinel pitfall: deliberately setting `0` or `false` is
  indistinguishable from "unset", so the database default wins.
- Fix it with a nullable property, constructor initialization, or an
  explicit sentinel value.
