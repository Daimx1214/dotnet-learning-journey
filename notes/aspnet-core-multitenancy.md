# Multi-Tenancy in ASP.NET Core

Multi-tenancy means one application serves many **tenants** —
separate customers, companies or organisations — while keeping each
tenant's data strictly isolated. The hard part is not serving many
tenants; it is guaranteeing that tenant A can never see, modify or
even count tenant B's data, including through bugs, caches and
forgotten query filters.

## The Three Data Models

| Model | How data is separated | Isolation | Cost / complexity |
| --- | --- | --- | --- |
| **Database per tenant** | One database per tenant | Strongest — a query physically cannot reach another tenant's rows | N databases to migrate, back up and monitor |
| **Shared database, shared schema** | One database; every table has a `TenantId` column | Weakest — isolation is a `WHERE` clause you must never forget | Cheapest; one migration, one backup |
| **Hybrid** | Small tenants share a database; large tenants get their own | Strong where it matters | Most complex; routing logic per tenant |

Database-per-tenant is the safe default when tenants are few and
data sensitivity is high (healthcare, finance). Shared schema wins
when tenants number in the thousands and each is small. The hybrid
model is where most real SaaS products end up: start shared, move
big tenants out as they grow.

## Tenant Resolution

Before a request can be served, the application must know *which*
tenant it belongs to. Common strategies:

- **Subdomain:** `acme.app.com` → tenant `acme`. Clean URLs, but
  needs wildcard DNS and TLS.
- **Header:** `X-Tenant-Id: acme`. Simple, and the standard choice
  for APIs and B2B integrations.
- **Claim:** the tenant id rides in the JWT (`tid` claim). Best when
  users belong to exactly one tenant and authentication already
  happens.
- **Path:** `app.com/acme/dashboard`. Works everywhere, but the
  tenant leaks into every route.

Resolution runs in middleware, early in the pipeline, and stores the
tenant in a scoped service — never in a static, which would leak
across requests.

```csharp
public sealed class TenantContext
{
    public required string TenantId { get; init; }
    public required string ConnectionString { get; init; }
}

app.Use(async (context, next) =>
{
    // Header-based resolution: X-Tenant-Id, falling back to the subdomain.
    string tenantId = context.Request.Headers["X-Tenant-Id"].FirstOrDefault()
        ?? context.Request.Host.Host.Split('.')[0];

    var tenantStore = context.RequestServices.GetRequiredService<ITenantStore>();
    var tenant = await tenantStore.GetTenantAsync(tenantId)
        ?? throw new InvalidOperationException($"Unknown tenant '{tenantId}'.");

    context.RequestServices.GetRequiredService<TenantContext>().TenantId = tenant.Id;
    await next();
});
```

## Per-Tenant Connection Strings

With database-per-tenant (or hybrid), the connection string is
resolved per request, not at startup. The `DbContext` gets its
connection string from the scoped `TenantContext`:

```csharp
public sealed class AppDbContext : DbContext
{
    private readonly TenantContext _tenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenant)
        : base(options) => _tenant = tenant;

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlServer(_tenant.ConnectionString);
}
```

Connection pooling still works — the pool is keyed by connection
string, so each tenant gets its own small pool. Watch the total pool
count when tenants are numerous; that is one more reason shared
schema wins at very high tenant counts.

## EF Core Query Filters for Tenant Isolation

In the shared-schema model, isolation is a global query filter on
every tenant-owned entity:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Order>().HasQueryFilter(o => o.TenantId == _tenant.TenantId);
    modelBuilder.Entity<Customer>().HasQueryFilter(c => c.TenantId == _tenant.TenantId);
}
```

The filter applies automatically to every LINQ query, including
`Include` and navigation loads — the two places where a manual
`Where` is most often forgotten. New entities must have their
`TenantId` stamped on insert (override `SaveChanges` to set it from
the current tenant), or a row with a null `TenantId` becomes
invisible to everyone — or worse, visible to no filter at all.

## Data-Isolation Pitfalls

- **A missing filter is a data breach.** One entity without a
  query filter exposes that whole table across tenants. Audit every
  entity, and write a test that creates two tenants and asserts each
  sees only its own rows.
- **Raw SQL bypasses filters.** `FromSqlRaw` and stored procedures
  do not apply `HasQueryFilter` — every raw query must include the
  `TenantId` predicate by hand.
- **Background jobs have no request.** A hosted service has no
  header or subdomain to resolve from; it must carry the tenant id
  explicitly (in the job payload) and set up a scope per tenant.
- **Caches must be tenant-keyed.** A cache key of `orders:42` shared
  across tenants serves tenant B tenant A's order. Always include
  the tenant id: `orders:{tenantId}:42`.
- **Migrations multiply.** Database-per-tenant means running every
  migration N times; automate it (a startup migrator that loops
  over tenants) or it will be skipped for tenant #37.
- **Cross-tenant admin views** need an explicit escape hatch — a
  separate admin context that deliberately disables the filter,
  never a flag on the normal request path.

## Key Takeaways

- Three models: database-per-tenant (strongest isolation, most
  operational cost), shared schema with a `TenantId` column
  (cheapest, isolation is a `WHERE` clause), hybrid (shared by
  default, dedicated for large tenants).
- Resolve the tenant early in middleware — subdomain, header, or
  JWT claim — and store it in a scoped service, never a static.
- Per-tenant connection strings come from the scoped tenant
  context; EF Core query filters (`HasQueryFilter`) enforce
  isolation on every LINQ query automatically.
- The classic pitfalls: a forgotten filter, raw SQL bypassing
  filters, background jobs without a tenant, caches not keyed by
  tenant, and migrations that must run once per database.
