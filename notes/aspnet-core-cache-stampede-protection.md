# Cache Stampede Protection in ASP.NET Core

A cache stampede (thundering herd) happens when a popular cache entry
expires and hundreds of concurrent requests all miss at once, all run the
expensive query or API call, and all write the same value back. The cache
exists to protect the database, yet at expiry it briefly does the opposite.
Protection means ensuring only one caller rebuilds the value while the rest
wait or serve slightly stale data.

## The Naive Pattern That Stampedes

```csharp
if (!cache.TryGetValue(key, out Product? product))
{
    product = await db.Products.FindAsync(id); // 500 requests run this
    cache.Set(key, product, TimeSpan.FromMinutes(5));
}
```

Every request that arrives between expiry and the first `Set` takes the miss
path. With 500 concurrent requests and a 200 ms query, the database receives
500 identical queries inside the same 200 ms window.

## Fix 1: Locking Around the Rebuild

```csharp
private static readonly SemaphoreSlim gate = new(1, 1);

if (!cache.TryGetValue(key, out Product? product))
{
    await gate.WaitAsync();
    try
    {
        // Double-check: another request may have filled it while we waited.
        if (!cache.TryGetValue(key, out product))
        {
            product = await db.Products.FindAsync(id);
            cache.Set(key, product, TimeSpan.FromMinutes(5));
        }
    }
    finally { gate.Release(); }
}
```

One global lock serializes rebuilds of unrelated keys too. A per-key lock
(for example `ConcurrentDictionary<string, SemaphoreSlim>`) avoids that, at
the cost of managing lock cleanup.

## Fix 2: HybridCache GetOrCreate

.NET 9's `HybridCache` builds stampede protection in: concurrent
`GetOrCreateAsync` calls for the same key share a single factory invocation,
and it layers an in-process cache over a distributed one.

```csharp
builder.Services.AddHybridCache();
```

```csharp
Product product = await hybridCache.GetOrCreateAsync(
    $"product:{id}",
    async ct => await db.Products.FindAsync([id], ct),
    cancellationToken: ct);
```

If 500 requests arrive on a cold key, the factory runs once and all 500
await the same result. This is the preferred approach on modern .NET.

## Fix 3: Probabilistic Early Expiration

Instead of everyone discovering expiry at the same instant, each request
randomly refreshes slightly before expiry, with probability rising as the
deadline approaches. One unlucky request rebuilds early while others keep
serving the still-valid value, so there is never a synchronized miss. This
needs the remaining TTL and rebuild cost stored with the entry, so it is more
code, but it also hides rebuild latency from users.

## Worked Example

A homepage query costs 200 ms and the entry lives 5 minutes. Unprotected,
expiry under 500 concurrent users fires 500 queries: 500 × 200 ms = 100
seconds of database work compressed into one burst. With `HybridCache`, the
same moment costs exactly 1 query (200 ms) and 499 waiters share its result —
a 500× reduction in database load at the worst instant.

## Common Pitfalls

- Locking but forgetting the double-check inside the lock, so waiters rebuild
  one after another anyway.
- Holding a lock across an `await` with `lock` instead of `SemaphoreSlim`;
  `lock` cannot span awaits and can deadlock.
- Caching failures: if the factory throws, do not cache the exception result
  for the full TTL, or a blip becomes a 5-minute outage.
- Identical TTLs for many hot keys, synchronizing their expiries; add jitter
  (for example ±10% random) to spread rebuilds out.
- Protecting only one server while a distributed cache expiry stampedes
  across every instance; `HybridCache` plus a distributed lock or
  stale-while-revalidate addresses the multi-instance case.

## Key Takeaways

- Stampedes happen at expiry, when concurrent misses rebuild the same value.
- Double-checked locking ensures one rebuild; per-key locks avoid contention.
- `HybridCache.GetOrCreateAsync` provides built-in stampede protection.
- Probabilistic early expiration and TTL jitter prevent synchronized expiry.
- Never cache failures for the full TTL.
