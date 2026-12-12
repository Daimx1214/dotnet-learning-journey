# Output Cache Policies in ASP.NET Core

Output caching stores whole responses on the server. Named policies
let you define expiry, variation, and tagging rules once and apply
them to many endpoints, and tags let you evict groups of entries
when the underlying data changes.

## Defining Named Policies

Policies are registered with `AddOutputCache` and applied per
endpoint or controller.

```csharp
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(builder => builder.Expire(TimeSpan.FromSeconds(10)));

    options.AddPolicy("Products", builder => builder
        .Expire(TimeSpan.FromMinutes(5))
        .Tag("products")
        .SetVaryByQuery("category", "page"));
});
```

```csharp
app.MapGet("/products", GetProducts).CacheOutput("Products");
```

A base policy applies to every endpoint that enables caching;
endpoints without a policy and without a base policy are not cached.

## Vary By

By default, entries vary by the full query string. Narrowing the
variation improves hit rates but must cover everything that changes
the response.

```csharp
options.AddPolicy("Localized", builder => builder
    .Expire(TimeSpan.FromMinutes(10))
    .SetVaryByHeader("Accept-Language")
    .SetVaryByQuery("id"));
```

`SetVaryByRouteValue` and custom `VaryByValue` callbacks cover route
parameters and computed keys such as tenant or user group.

## Tags and Eviction

Tags group entries so they can be invalidated together through
`IOutputCacheStore.EvictByTagAsync` after a write.

```csharp
app.MapPost("/products", async (Product product, IOutputCacheStore cache) =>
{
    await SaveAsync(product);
    await cache.EvictByTagAsync("products", default);
    return Results.Created($"/products/{product.Id}", product);
});
```

## Pitfalls and When to Use

- Responses with `Set-Cookie` headers, or requests carrying an
  `Authorization` header, are not cached by default; do not cache
  personalized content under a shared policy.
- Locking prevents cache stampedes: concurrent misses for one key
  wait for a single render, which is on by default.
- The default store is in-memory and per-instance; behind a load
  balancer, instances diverge unless you plug in a distributed store.
- Eviction by tag only removes entries that were tagged; forgetting
  `.Tag(...)` on one policy leaves stale pages behind.
- Use output caching for expensive, mostly-static GET responses;
  use data-level caching when only part of a page is expensive.

## Key Takeaways

- Named policies bundle expiry, vary-by, and tag rules.
- Base policies cover all cache-enabled endpoints.
- Narrow vary-by settings to raise hit rates safely.
- Tags plus `EvictByTagAsync` invalidate groups after writes.
- Never cache personalized or authorized responses by default.
