# IDbContextFactory in EF Core

## The Problem: One DbContext Per Lifetime

A `DbContext` is not thread-safe. It is designed for one unit of work on one thread: one request in ASP.NET Core, or one operation in a background service. `AddDbContext` registers the context as scoped, which is exactly right for a normal web request, but it breaks in two common situations. In Blazor Server, a circuit lives far longer than a request, so a scoped context injected into a component stays alive for the whole session and goes stale. In background work, a hosted service or a `Task.Run` has no scope at all, so there is no context to inject. `IDbContextFactory` solves both: instead of injecting a context, you inject a factory and create a fresh, short-lived context exactly when you need one.

## AddDbContextFactory and PooledDbContextFactory

Register the factory with `AddDbContextFactory`. The pooled variant, `AddPooledDbContextFactory`, keeps a pool of reusable context instances, which avoids the cost of building a new context (resolving services, compiling the model) on every creation. The model is compiled once and shared; pooling only reuses the instance shell.

```csharp
var builder = WebApplication.CreateBuilder(args);

// Pooled factory: reuses context instances, best for high-throughput use.
builder.Services.AddPooledDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Non-pooled factory: creates a fresh instance each time.
// builder.Services.AddDbContextFactory<AppDbContext>(options =>
//     options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
```

Use the pooled factory when contexts are created frequently (Blazor components, background loops). Use the non-pooled factory when you need to guarantee a completely fresh instance, for example when a context's internal state must never leak between operations. Both return an `IDbContextFactory<AppDbContext>`.

## Blazor Server Scenarios

In Blazor Server, each component should create its own context for each operation and dispose it immediately. Never inject a scoped `DbContext` into a Blazor component: the circuit outlives the request scope, the context accumulates tracked entities for the whole session, and concurrent events on the same circuit will use the same context from different threads.

```razor
@inject IDbContextFactory<AppDbContext> DbFactory

@code {
    private List<Product> _products = new();

    protected override async Task OnInitializedAsync()
    {
        await using var context = await DbFactory.CreateDbContextAsync();
        _products = await context.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    private async Task AddProductAsync(string name, decimal price)
    {
        // A fresh context per operation: short-lived, never shared.
        await using var context = await DbFactory.CreateDbContextAsync();
        context.Products.Add(new Product { Name = name, Price = price });
        await context.SaveChangesAsync();
    }
}
```

`CreateDbContextAsync` is the async factory method; prefer it over the synchronous `CreateDbContext` in UI code so the pool handover does not block. `await using` disposes the context (returning it to the pool) as soon as the operation ends.

## Parallel Background Work

A background service that processes items in parallel needs one context per parallel operation, because a single context cannot be shared across threads. The factory makes that natural: each iteration creates its own context.

```csharp
public sealed class OrderProcessingService : BackgroundService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public OrderProcessingService(IDbContextFactory<AppDbContext> dbFactory)
        => _dbFactory = dbFactory;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await using var context = await _dbFactory.CreateDbContextAsync(stoppingToken);
            var pending = await context.Orders
                .Where(o => o.Status == "Pending")
                .Take(50)
                .ToListAsync(stoppingToken);

            // One context per order: parallel work never shares a context.
            await Parallel.ForEachAsync(pending, stoppingToken, async (order, token) =>
            {
                await using var orderContext = await _dbFactory.CreateDbContextAsync(token);
                var tracked = await orderContext.Orders.FindAsync(new object[] { order.Id }, token);
                if (tracked is not null)
                {
                    tracked.Status = "Processed";
                    await orderContext.SaveChangesAsync(token);
                }
            });

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
```

## Lifetime Management

Three rules cover almost every mistake with factories:

1. **Create late, dispose early.** Create the context at the start of the operation that needs it and dispose it (with `await using`) as soon as that operation ends. A context that lives for a whole background loop accumulates tracked entities and memory.
2. **Never share a context across threads.** If two threads need the database at the same time, each gets its own context from the factory. Sharing one context throws `InvalidOperationException` ("A second operation was started on this context...").
3. **Do not cache a created context.** The factory is the long-lived service; the context is the short-lived product. Store the factory in a field, never the context.

`CreateDbContextAsync` accepts a `CancellationToken`, and with the pooled factory the returned context is reset before reuse, so no tracked entities or configuration leak from the previous user.

## Key Takeaways

- A `DbContext` is not thread-safe and is meant for one short unit of work; `AddDbContext` (scoped) breaks in Blazor Server circuits and in background services that have no scope.
- `IDbContextFactory` lets you create a fresh context on demand; `AddPooledDbContextFactory` additionally reuses instances from a pool for high-throughput scenarios.
- In Blazor Server, inject the factory (never a scoped context) and create a context per operation with `await using var context = await DbFactory.CreateDbContextAsync()`.
- For parallel background work, give each parallel operation its own context from the factory; sharing one context across threads throws.
- Create contexts late, dispose them early, and store the factory in a field, never a created context.
