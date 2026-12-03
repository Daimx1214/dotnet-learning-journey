# DbContext Lifetime in ASP.NET Core

## The Scoped Default

`DbContext` is registered as **scoped** by `AddDbContext<T>` — one instance per HTTP request. Every service that uses it inside the same request shares that instance, so change tracking, the identity map, and the unit of work all line up for the duration of the request. This is the correct default for nearly every web application.

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
```

## Why Singleton Is Wrong

Registering a `DbContext` as a singleton breaks two guarantees at once. First, `DbContext` is **not thread-safe**: concurrent requests sharing one instance corrupt its internal state and throw exceptions such as "A second operation was started on this context before a previous operation completed". Second, its change tracker is a long-lived cache: entities loaded hours ago stay tracked, so reads return stale data and `SaveChanges` can persist changes you never intended. A singleton `DbContext` also grows memory unboundedly as it tracks more entities. Do not do it.

## DbContext Pooling

`AddDbContextPool<T>` keeps a pool of reusable context instances. Between requests, EF Core resets the instance (clears the change tracker) and hands it to the next request, avoiding the cost of constructing a new context and its internal service provider. Pooling is safe because instances are still scoped to one request at a time.

```csharp
builder.Services.AddDbContextPool<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")),
    poolSize: 128); // default pool size is 128
```

Do not use pooling if you override `OnConfiguring` with per-instance state or hold a reference to a context beyond the request, because a pooled instance is reused.

## The Per-Request Flow

A typical request flows like this: the framework creates a scope, resolves the `DbContext` (and any repository/service that depends on it) from that scope, the handler runs queries and `SaveChanges`, and the scope is disposed at the end of the request, disposing the context and returning its database connection to the pool. Services that live longer than a request (singletons) must never capture a scoped `DbContext` in their constructor — that is the captive-dependency problem, and ASP.NET Core's default validation throws `InvalidOperationException` for it in development.

## Background Services Need a Scope

A hosted service is a singleton, so it cannot inject `DbContext` directly. Instead inject `IServiceScopeFactory` and create a short-lived scope for each unit of work:

```csharp
public sealed class OrderCleanupService(IServiceScopeFactory scopes) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Orders.Where(o => o.IsStale).ExecuteDeleteAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
```

Each iteration gets a fresh context, so tracked entities never accumulate and a failed iteration does not poison the next one.

## DbContextFactory

`AddDbContextFactory<T>` registers an `IDbContextFactory<T>` (a singleton) that can create a brand-new context on demand. Use it in Blazor Server components, where a component's lifetime outlasts a request, or in any code that needs a context outside a scope:

```csharp
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// in a component or service
await using var db = await factory.CreateDbContextAsync();
var products = await db.Products.ToListAsync();
```

The caller owns the context and must dispose it. Factory-created contexts are not pooled by default; combine with `AddPooledDbContextFactory<T>` when creation cost matters.

## Key Takeaways

- `DbContext` is scoped by default: one instance per request, which matches its unit-of-work design.
- A singleton `DbContext` is unsafe (not thread-safe) and returns stale tracked data; never register one.
- `AddDbContextPool` reuses reset instances between requests and is safe for ordinary request handling.
- Background services must create a scope per unit of work via `IServiceScopeFactory`.
- `IDbContextFactory<T>` is the right tool for Blazor Server and other scope-less code, and the caller must dispose the context.
