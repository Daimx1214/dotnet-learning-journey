# Negative Caching

Negative caching stores the fact that something does not exist — a missing user, product, or DNS record — so repeated lookups for it do not hit the database or upstream service every time. It is a standard defence against repeated misses, whether from bugs, stale links, or probing traffic.

## How It Works

- On a lookup, check the cache first; a cached "not found" marker is returned immediately.
- On a cache miss, query the source of truth; if the item exists, cache it normally.
- If the item does not exist, cache a negative entry (a sentinel value) with its own, usually shorter, TTL.
- When the item is later created, invalidate or overwrite the negative entry so it becomes visible promptly.
- Bound the negative cache size so attackers enumerating random keys cannot fill memory with junk entries.

## Worked Example

- A stale link causes `10,000` lookups per minute for a deleted product id.
- Each database lookup takes `2 ms`, so without negative caching this one missing key costs `10,000 x 2 ms = 20,000 ms`, i.e. `20` seconds of database time every minute.
- With a negative entry cached for `60` seconds, the database sees about `1` lookup per minute for that key instead of `10,000`: a reduction of `(10,000 - 1) / 10,000 = 99.99%`.
- The trade-off is staleness: if the product is recreated `10` seconds after the negative entry was cached, it can stay invisible for up to `60 - 10 = 50` more seconds unless creation invalidates the entry.

## Code Sketch

```csharp
public async Task<Product?> GetProductAsync(string id, CancellationToken ct)
{
    string key = $"product:{id}";
    string? cached = await _cache.GetStringAsync(key, ct);
    if (cached == "__missing__")
        return null;
    if (cached is not null)
        return JsonSerializer.Deserialize<Product>(cached);

    Product? product = await _db.Products
        .FirstOrDefaultAsync(p => p.Id == id, ct);

    if (product is null)
    {
        await _cache.SetStringAsync(key, "__missing__",
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
            }, ct);
        return null;
    }

    await _cache.SetStringAsync(key, JsonSerializer.Serialize(product),
        new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        }, ct);
    return product;
}
```

- Negative TTLs should be shorter than positive TTLs because "not found" becomes wrong the moment the item is created.
- Distinguish "does not exist" from "lookup failed": caching a transient error as a negative entry hides real data.
- Negative caching can mask data-replication lag, where a just-created item is not yet visible on a replica.

## Key Takeaways

- Caching absence protects the source of truth from repeated-miss traffic.
- Short negative TTLs plus invalidation on create keep the staleness window small.
- Never cache errors as if they were confirmed non-existence.
