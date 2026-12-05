# Response Caching Middleware vs Output Caching

ASP.NET Core has two server-side caching features with confusingly similar
names, and they solve different problems. **Response Caching** is the
older middleware: it stores responses and serves them only when the
request's headers say a cached copy is acceptable — it follows the HTTP
caching spec strictly. **Output Caching** (ASP.NET Core 7+) is the newer,
more practical one: it caches the response on the server and serves it
regardless of request headers, with policies, tags, and invalidation.

## Response Caching: Spec-Compliant, Client-Driven

Response Caching middleware (`UseResponseCaching`) only caches a response
when the response carries cacheable headers, and only serves it when the
request allows it. It never sets caching headers itself — your endpoint
must.

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddResponseCaching();

var app = builder.Build();
app.UseResponseCaching();

app.MapGet("/weather", () =>
{
    var forecast = GetForecast();
    return Results.Ok(forecast);
});

// Without cacheable response headers, the middleware stores nothing.
```

The correct way with Response Caching is the `[ResponseCache]` attribute
(or `ResponseCache` metadata) on the endpoint:

```csharp
app.MapGet("/weather", () => Results.Ok(GetForecast()))
   .WithMetadata(new ResponseCacheAttribute
   {
       Duration = 60,                        // max-age=60
       Location = ResponseCacheLocation.Any, // public
       VaryByHeader = "Accept-Encoding",
   });
```

This emits `Cache-Control: public,max-age=60` and `Vary: Accept-Encoding`.
The middleware then stores the response and replays it for matching
requests — but only if the request has no `Cache-Control: no-cache` and
no `Authorization` header (responses to authenticated requests are never
cached by this middleware).

## Output Caching: Server-Driven, Policy-Based

Output Caching (`AddOutputCache` / `UseOutputCache`) caches on the server
and serves cached responses even when the client sends `no-cache` — it is
designed for "this endpoint's output is expensive, recompute it at most
once a minute", not for HTTP-spec compliance.

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(p => p.Expire(TimeSpan.FromSeconds(60)));
    options.AddPolicy("Products", p => p
        .Expire(TimeSpan.FromMinutes(5))
        .Tag("products"));
});

var app = builder.Build();
app.UseOutputCache();

app.MapGet("/products", () => Results.Ok(GetProducts()))
   .CacheOutput("Products");
```

The killer feature is **invalidation by tag**. When a product changes, evict
just that tag instead of waiting for expiry or clearing the whole cache:

```csharp
app.MapPost("/products", async (Product p, IOutputCacheStore store) =>
{
    SaveProduct(p);
    await store.EvictByTagAsync("products", default);
    return TypedResults.Created($"/products/{p.Id}", p);
});
```

Output Caching also supports `VaryByQueryKeys`, `VaryByHeader`, and
`VaryByValue` (e.g. per-user via a custom `IOutputCachePolicy`), and it
works with authenticated responses when you tell it to — unlike Response
Caching, which refuses them outright.

## Headers and Vary: What Each One Does

| Concept | Response Caching | Output Caching |
|---|---|---|
| Sets `Cache-Control` itself | No — endpoint must | Yes, via policy |
| Respects request `no-cache` | Yes (serves fresh) | No (serves cached) |
| Caches authenticated responses | Never | Yes, with a policy |
| `Vary` support | `VaryByHeader` only | Header, query keys, custom values |
| Invalidation | Expiry only | Tags + expiry |
| Needs `Use...` middleware | `UseResponseCaching()` | `UseOutputCache()` |

`Vary` matters in both: `Vary: Accept-Encoding` means the cache keeps a
separate copy per encoding (gzip vs br vs identity). Forget it, and a
client that asked for gzip can receive a Brotli-compressed body it cannot
decode. `VaryByQueryKeys("page")` in Output Caching keeps a separate entry
per page number instead of collapsing all pages into one cached response.

## When Each Applies

**Use Response Caching when** the response is genuinely public and
cacheable by *any* HTTP cache — browsers, CDNs, proxies — and you want
standard `Cache-Control` semantics. A public weather endpoint or a
marketing page is the classic case. It also composes with a CDN: the
headers it relies on are the same ones Cloudflare or Azure Front Door
reads.

**Use Output Caching when** the goal is reducing load on *your* server:
an expensive database query behind an endpoint, a rendered report, a
catalog page. Its tags and invalidation are the reason it exists — you
get stale-while-revalidate-style freshness control without waiting for a
TTL to expire.

**Use neither when** the response is per-user and private (unless Output
Caching is configured with per-user variation), when it contains a CSRF
token or other one-time value, or when the data changes on every request
anyway — caching a response that is never reused just burns memory.

## Worked Example: Two Requests, One Minute Apart

Endpoint: `GET /products?page=2`, Output Caching policy expires after
5 minutes, `VaryByQueryKeys("page")`.

| Request | What happens | Response time |
|---|---|---|
| 12:00:00, `?page=2` | Cache miss — handler runs, DB queried (180 ms), result stored under key `page=2` | ~180 ms |
| 12:00:40, `?page=2` | Cache hit — served from memory | ~2 ms |
| 12:00:45, `?page=3` | Cache miss — different vary key, handler runs | ~180 ms |
| 12:05:01, `?page=2` | Expired (5 min elapsed) — handler runs again | ~180 ms |

With Response Caching instead, the same sequence only replays the cached
copy if the second request carries no `no-cache` and no `Authorization`
header — a browser refresh (which sends `Cache-Control: max-age=0`) would
bypass it and hit the handler again. That single difference decides which
middleware fits: client-controlled freshness, or server-controlled
freshness.

## Key Takeaways

- Response Caching follows the HTTP spec: it needs cacheable response
  headers, and a client `no-cache` bypasses it.
- Output Caching is server-controlled: it serves cached responses
  regardless of request headers, and adds policies, tags, and
  invalidation.
- `Vary` (or `VaryByQueryKeys`) is mandatory whenever the response
  differs by header or query value — otherwise clients get each other's
  responses.
- Invalidate by tag (`EvictByTagAsync`) when data changes; do not wait
  for TTL expiry on data your users just edited.
- Response Caching never caches authenticated responses; Output Caching
  can, but only with an explicit per-user variation policy.
- Pick Response Caching for public, CDN-friendly resources and Output
  Caching for expensive server-side rendering you want to recompute
  rarely.
