# Server-Timing Header in ASP.NET Core

The `Server-Timing` header tells the browser how long the server spent on each part of a request. It is a standard response header (`Server-Timing: db;dur=12.4, cache;dur=3.1, total;dur=18.2`) that DevTools displays in the Network tab — no JavaScript, no extra request, and no log diving needed to see where server time went.

## What It Measures

Each entry is a named metric with an optional duration in milliseconds and an optional description:

```http
Server-Timing: db;dur=12.4;desc="Database query", cache;dur=3.1, total;dur=18.2
```

Typical entries are the phases of a request: database, cache, external API call, rendering, and the total. The `total` entry is the wall-clock time from request start to response start. Durations are per-request values — the same endpoint returns different numbers on every call, which is exactly what makes the header useful for spotting slow requests in the wild rather than in a benchmark.

## ServerTiming Middleware Pattern

ASP.NET Core has no built-in Server-Timing middleware, so the usual pattern is a small custom middleware that starts a `Stopwatch`, stores a collector in `HttpContext.Items`, and writes the header just before the response leaves:

```csharp
public sealed class ServerTimingMiddleware
{
    private readonly RequestDelegate _next;

    public ServerTimingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var timings = new ServerTimingCollection();
        context.Items["ServerTiming"] = timings;

        var total = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            total.Stop();
            timings.Add("total", total.Elapsed.TotalMilliseconds);

            if (!context.Response.HasStarted)
            {
                context.Response.Headers.ServerTiming = timings.ToString();
            }
        }
    }
}

public sealed class ServerTimingCollection
{
    private readonly List<(string Name, double DurationMs, string? Description)> _entries = new();

    public void Add(string name, double durationMs, string? description = null) =>
        _entries.Add((name, durationMs, description));

    public override string ToString() => string.Join(", ", _entries.Select(e =>
        e.Description is null
            ? $"{e.Name};dur={e.DurationMs:F1}"
            : $"{e.Name};dur={e.DurationMs:F1};desc=\"{e.Description}\""));
}
```

Register it early in the pipeline so `total` covers as much of the request as possible, and guard with `Response.HasStarted` — once the response body has started streaming, headers can no longer be changed.

## Appending Metrics from Anywhere in the Request

Because the collector lives in `HttpContext.Items`, any service that has access to the current `HttpContext` can add a metric. A repository or cache wrapper times itself and records the result:

```csharp
public sealed class TimedOrderRepository
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TimedOrderRepository(IHttpContextAccessor httpContextAccessor) =>
        _httpContextAccessor = httpContextAccessor;

    public async Task<Order?> GetOrderAsync(int id)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            return await LoadOrderFromDatabaseAsync(id);
        }
        finally
        {
            sw.Stop();
            if (_httpContextAccessor.HttpContext?.Items["ServerTiming"]
                    is ServerTimingCollection timings)
            {
                timings.Add("db", sw.Elapsed.TotalMilliseconds, "Database query");
            }
        }
    }
}
```

This keeps timing concerns out of controllers: the data layer reports its own cost, and the middleware assembles the header. A helper extension method (`context.AddServerTiming("db", ms)`) makes the call sites one line each. Register `IHttpContextAccessor` with `builder.Services.AddHttpContextAccessor()` — it is not registered by default.

A typical request ends up with entries like these:

| Metric | What it covers | Typical value |
| --- | --- | --- |
| `db` | Database queries | 5–50 ms |
| `cache` | Cache lookups | 0.5–5 ms |
| `external` | Downstream HTTP calls | 50–500 ms |
| `render` | View / JSON serialization | 1–10 ms |
| `total` | Whole request, middleware to middleware | Sum of the above plus overhead |

## Reading It in DevTools

Open Chrome or Edge DevTools, go to the **Network** tab, click a request, and look at the **Timing** sub-tab: the Server-Timing entries appear there as a breakdown of server time, alongside the browser's own timings (DNS, connect, TTFB). You can also read the raw header in the **Headers** tab, or from JavaScript via the Performance API:

```javascript
const entries = performance.getEntriesByType("navigation");
for (const entry of entries) {
    for (const timing of entry.serverTiming) {
        console.log(`${timing.name}: ${timing.duration}ms`);
    }
}
```

`PerformanceResourceTiming.serverTiming` exposes the same data for `fetch` and `XMLHttpRequest` calls, so a single-page app can log slow server phases to its own telemetry without a backend change.

## Things to Watch

- **Overhead is tiny but not zero.** A `Stopwatch` start/stop pair costs tens of nanoseconds; the header itself adds bytes to every response. Keep the entry count small (under ~10) and the descriptions short.
- **Do not leak internals.** Metric names and descriptions go to every client, so never include SQL text, connection details, or internal service names. `db` is fine; `db;desc="SELECT * FROM users WHERE..."` is not.
- **Per-request values only.** Server-Timing describes one request, not an aggregate. For trends and alerts, use `System.Diagnostics.Metrics` (see the metrics note) and a backend like Prometheus — the two complement each other.
- **Caching interplay.** A CDN or proxy may strip unknown headers or serve a cached response whose header describes the original request. If timings look stale, check whether the response came from cache (`Age`, `X-Cache`).

## Key Takeaways

- `Server-Timing` exposes per-request server timings in a standard header that DevTools shows in the Network tab's Timing view.
- ASP.NET Core has no built-in middleware for it; the pattern is a small middleware plus a collector stored in `HttpContext.Items`.
- Any service with `IHttpContextAccessor` can add its own metric (db, cache, external), keeping timing next to the code that spends the time.
- Keep entries few and descriptions free of internal details — the header goes to every client.
- Server-Timing is for per-request diagnosis; use `System.Diagnostics.Metrics` and Prometheus for trends and alerting.
