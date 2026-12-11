# Named Query Filters in EF Core

EF Core has long supported one global query filter per entity, often
used for soft delete or multi-tenancy. EF Core 10 adds named query
filters: several filters per entity, each with a name, so they can be
enabled or disabled individually per query.

## The Single-Filter Limitation

Before named filters, combining soft delete with a tenant filter
meant one combined predicate, and `IgnoreQueryFilters()` disabled
everything at once. An admin screen that needed deleted rows still
had to respect the tenant boundary, which forced awkward workarounds.

## Defining Named Filters

Pass a name to `HasQueryFilter`. Multiple calls with different names
stack, and all enabled filters apply together with AND semantics.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Product>()
        .HasQueryFilter("SoftDelete", p => !p.IsDeleted);

    modelBuilder.Entity<Product>()
        .HasQueryFilter("Tenant", p => p.TenantId == _tenantId);
}
```

A filter defined without a name keeps the old behaviour and is
treated as the unnamed filter for that entity.

## Disabling Filters Selectively

`IgnoreQueryFilters` gains an overload that takes the names to
ignore, leaving the other filters active.

```csharp
// Admin view: show deleted products, still limited to this tenant.
var products = await db.Products
    .IgnoreQueryFilters(["SoftDelete"])
    .ToListAsync();

// Maintenance job: bypass everything.
var all = await db.Products
    .IgnoreQueryFilters()
    .ToListAsync();
```

This precision is the main win: each concern can be lifted without
dropping the safety net of the others.

## Filters and Related Data

Filters apply wherever the entity is queried, including through
`Include` navigations and joins, so a soft-deleted child row does not
leak into a parent's collection. Required navigations whose target is
filtered out can make the parent disappear from results, because EF
Core treats the relationship as an inner join.

## Pitfalls and When to Use

- Named filters require EF Core 10; on earlier versions only one
  unnamed filter per entity is allowed.
- Filter expressions capture context values such as the tenant id;
  keep them simple so EF Core can translate them to SQL.
- Ignoring a tenant filter is a security-sensitive operation; audit
  every call site that names it.
- Filters do not affect `Find` when the entity is already tracked,
  and they do not stop you saving rows that violate the predicate.
- Give filters stable, meaningful names; they become part of your
  query code and renaming one is a breaking change for callers.

## Key Takeaways

- EF Core 10 allows multiple named query filters per entity.
- All enabled filters combine with AND semantics.
- `IgnoreQueryFilters(["Name"])` disables only the named filters.
- Soft delete plus multi-tenancy is the classic use case.
- Treat ignoring a tenant filter as a security decision.
