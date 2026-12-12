# Entity Type Configuration Classes in EF Core

As a model grows, configuring everything inside `OnModelCreating`
turns it into a long, hard-to-review method. EF Core lets each entity
have its own configuration class implementing
`IEntityTypeConfiguration<T>`, keeping mappings next to the domain.

## Writing a Configuration Class

The class receives an `EntityTypeBuilder<T>` and uses the same
Fluent API as `OnModelCreating`.

```csharp
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Price).HasPrecision(18, 2);
        builder.HasIndex(p => p.Sku).IsUnique();
    }
}
```

## Applying Configurations

Apply one explicitly, or scan an assembly for all of them.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplyConfiguration(new ProductConfiguration());

    // Or discover every configuration in this assembly:
    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(AppDbContext).Assembly);
}
```

`ApplyConfigurationsFromAssembly` finds every non-abstract class
implementing `IEntityTypeConfiguration<T>` with a parameterless
constructor and applies it. An overload accepts a filter predicate
when only some configurations should load, for example per provider.

## Ordering and Overrides

Configurations are applied in the order discovered, and later
configuration of the same aspect overrides earlier calls. That makes
assembly scanning convenient but means conflicting settings in two
classes resolve silently; keep one configuration class per entity.

## Pitfalls and When to Use

- A configuration class without a public parameterless constructor
  is skipped by assembly scanning, with no error.
- Scanning the wrong assembly (for example the web project instead of
  the data project) silently applies nothing.
- Data annotations and Fluent API can coexist; Fluent configuration
  wins where both specify the same thing.
- Migrations still come from the final model, so moving configuration
  into classes should not produce a migration if nothing changed.
- Use classes once a model passes a handful of entities; for two or
  three entities, `OnModelCreating` alone is fine.

## Key Takeaways

- `IEntityTypeConfiguration<T>` keeps each entity's mapping separate.
- `ApplyConfigurationsFromAssembly` discovers them automatically.
- A parameterless constructor is required for scanning.
- One class per entity avoids silent override conflicts.
- The resulting model, and migrations, are unchanged by the move.
