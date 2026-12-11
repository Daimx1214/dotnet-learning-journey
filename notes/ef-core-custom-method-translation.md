# EF Core Custom Method Translation

When a LINQ query calls a method EF Core does not know, translation
fails with "could not be translated". For database functions with no
built-in mapping you can teach EF Core to translate your own static
method into SQL, instead of scattering raw SQL through the codebase.

## DbFunction mapping

`[DbFunction]` on a static method (or `modelBuilder.HasDbFunction`)
maps the call to a scalar database function. The method body is never
executed in LINQ queries; it exists so the expression tree has a
target. Give it a body that throws, so accidental client use is loud.

```csharp
public static class Db
{
    [DbFunction("SOUNDEX", IsBuiltIn = true)]
    public static string Soundex(string value)
        => throw new NotSupportedException();
}

var matches = await db.Customers
    .Where(c => Db.Soundex(c.LastName) == Db.Soundex("Smith"))
    .ToListAsync();
```

`IsBuiltIn = true` means no schema prefix is emitted. For your own
scalar UDF, omit it and set `Schema` if needed.

## Translating to an expression, not a function

Sometimes there is no function, just an expression pattern. Register a
method translator via `IMethodCallTranslatorPlugin` in a custom
provider extension, or simpler: use `EF.Functions` collations and
provider functions first, and only write a translator when the pattern
repeats. A translator receives the `MethodInfo` and translated
arguments and returns a `SqlExpression`.

```csharp
// Inside a MethodCallTranslator:
if (method.Name == nameof(StringExtensions.StartsWithAny))
{
    // Build: col LIKE @p0 + '%' OR col LIKE @p1 + '%'
}
```

This is provider-level work; most applications never need it.

## HasTranslation for computed members

For a property or method that should become a SQL fragment, EF Core
supports `HasTranslation` on a mapped function or a computed column
with `HasComputedColumnSql`. Computed columns are often the better
answer: the database maintains the value and it can be indexed.

```csharp
modelBuilder.Entity<Order>()
    .Property(o => o.Total)
    .HasComputedColumnSql("[Quantity] * [UnitPrice]", stored: true);
```

## Pitfalls and complexity

- A `[DbFunction]` method called outside a query throws by design;
  do not reuse it as a normal helper.
- Nullable arguments: SQL functions usually return NULL for NULL
  input, while C# would throw; tests must reflect SQL semantics.
- Client evaluation fallback no longer happens silently in modern EF
  Core for `Where`; untranslatable code throws instead of pulling the
  table into memory. That is a feature.
- Scalar UDFs in predicates can block index use and parallelism;
  prefer built-in functions or computed columns where possible.

## Key Takeaways

- `[DbFunction]` maps a static method to a SQL scalar function for
  LINQ translation.
- Custom translators exist for expression patterns, but are rarely
  needed in application code.
- Computed columns beat UDFs when the value is row-local and indexable.
- Untranslatable LINQ throws; fix the mapping, do not force client
  evaluation over a whole table.
