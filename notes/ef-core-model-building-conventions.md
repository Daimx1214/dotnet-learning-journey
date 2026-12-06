# EF Core Model-Building Conventions

Data annotations and the fluent API configure one entity at a time.
**Conventions** configure the model by rule — every string gets a
max length, every table gets a schema, every `CreatedAt` gets a
default value — so the model stays consistent without repeating the
same fluent call on forty entities.

## Pre-Convention Configuration

The simplest form: in `OnModelCreating`, call `ConfigureConventions`
with rules that apply before any entity configuration runs.

```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    // Every string property gets a max length unless configured otherwise.
    configurationBuilder.Properties<string>().HaveMaxLength(200);

    // Every decimal property defaults to decimal(18, 2).
    configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

    // Every DateTime property is stored as datetime2.
    configurationBuilder.Properties<DateTime>().HaveColumnType("datetime2");
}
```

Pre-convention configuration is a *default*: explicit fluent-API
calls and data annotations on a specific property override it, so
one entity can still opt out.

## Custom Conventions

For rules that need to look at the model — naming, relationships,
computed defaults — implement one of the convention interfaces and
register it in `ConfigureConventions`.

```csharp
// Rule: every entity with an Id property gets it as the key,
// and every table name is the pluralized entity name in the app schema.
public sealed class AppConventions :
    IEntityTypeAddedConvention,
    IModelFinalizingConvention
{
    public void ProcessEntityTypeAdded(
        IConventionEntityTypeBuilder entityTypeBuilder,
        IConventionContext<IConventionEntityTypeBuilder> context)
    {
        var entityType = entityTypeBuilder.Metadata;
        if (entityType.FindPrimaryKey() is null &&
            entityType.FindProperty("Id") is { } id)
        {
            entityTypeBuilder.HasKey(id);
        }
    }

    public void ProcessModelFinalizing(
        IConventionModelBuilder modelBuilder,
        IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            // Skip owned types and keyless entities.
            if (entityType.IsOwned() || entityType.FindPrimaryKey() is null)
                continue;

            entityType.SetTableName(entityType.DisplayName() + "s");
            entityType.SetSchema("app");
        }
    }
}

protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.Conventions.Add(_ => new AppConventions());
}
```

## The Convention Interfaces, by Timing

| Interface | Runs when |
| --- | --- |
| `IEntityTypeAddedConvention` | An entity type is added to the model |
| `IPropertyAddedConvention` | A property is discovered |
| `IForeignKeyAddedConvention` | A relationship is discovered |
| `IModelFinalizingConvention` | The model is complete, before validation |
| `IEntityTypeBaseTypeChangedConvention` | An inheritance base type changes |

`IModelFinalizingConvention` is the workhorse: the whole model is
visible, so rules can look across entities (for example, "every
entity that has a `TenantId` gets a global query filter").

## A Real-World Example: Soft Delete by Convention

```csharp
public sealed class SoftDeleteConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(
        IConventionModelBuilder modelBuilder,
        IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Equal(
                Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted)),
                Expression.Constant(false));
            var filter = Expression.Lambda(body, parameter);

            entityType.SetQueryFilter(filter);
        }
    }
}
```

One convention, and every `ISoftDeletable` entity is filtered
automatically — no per-entity `HasQueryFilter` call to forget.

## Gotchas

- **Conventions run during model building, which is cached.**
  Changing a convention requires an app restart; in development
  that is automatic, in production it is a deploy.
- **Order matters.** Pre-convention configuration runs first,
  then conventions in registration order, then explicit fluent
  configuration. A convention that sets a value a later explicit
  call overrides is silently undone — register conventions before
  the configuration that should win.
- **Keep conventions small and testable.** A convention that
  reaches into the database or reads configuration is a hidden
  dependency. The model should build the same way in tests and in
  production.
- **Migrations see the result.** Conventions change the model, and
  the model drives migrations — a new convention can generate a
  migration that renames tables or changes column types across the
  whole database. Review that migration before applying it.

## Key Takeaways

- Pre-convention configuration sets defaults for the whole model —
  explicit fluent calls and annotations on a property still win.
- Custom conventions implement interfaces like
  `IEntityTypeAddedConvention` and `IModelFinalizingConvention`;
  the finalizing convention sees the whole model at once.
- One convention can apply a rule everywhere — soft-delete filters
  for every `ISoftDeletable` entity, keys for every `Id` property.
- Conventions run during model building, which is cached — changing
  one needs an app restart.
- A new convention changes the model and therefore the migrations:
  review the generated migration before applying it.
