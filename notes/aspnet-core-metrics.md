# Metrics in ASP.NET Core with System.Diagnostics.Metrics

`System.Diagnostics.Metrics` is .NET's built-in metrics API (since .NET 6). It lets an ASP.NET Core app record counters, histograms, and gauges, and export them to OpenTelemetry, Prometheus, or any other observability backend — with no third-party metrics library required.

## Meter, Instruments, and the Basics

A `Meter` is a named group of instruments, usually one per library or component. Instruments are the things you actually record on:

```csharp
public sealed class OrderMetrics
{
    private static readonly Meter Meter = new("MyApp.Orders", "1.0.0");

    private readonly Counter<long> _ordersPlaced =
        Meter.CreateCounter<long>("orders.placed", unit: "orders",
            description: "Total orders placed.");

    private readonly Histogram<double> _orderValue =
        Meter.CreateHistogram<double>("orders.value", unit: "USD",
            description: "Order value distribution.");

    public void OrderPlaced(decimal value, string region)
    {
        var tags = new TagList { { "region", region } };
        _ordersPlaced.Add(1, tags);
        _orderValue.Record((double)value, tags);
    }
}
```

Create the `Meter` once (static is fine) and keep it for the app's lifetime. Instruments are cheap to create but are meant to be long-lived; do not create a new `Counter` per request.

## Counter, Histogram, and Gauge

| Instrument | Use for | Example |
| --- | --- | --- |
| `Counter<T>` | Monotonically increasing totals | Requests served, orders placed, errors |
| `Histogram<T>` | Distributions of values | Request duration, order value, payload size |
| `ObservableGauge<T>` | A current value sampled on demand | Queue depth, cache size, active connections |
| `UpDownCounter<T>` | A value that goes up and down | Active sessions, in-flight requests |

A `Gauge` does not exist as a directly-recorded instrument: the observable pattern is used instead. The runtime calls your callback whenever a listener scrapes the meter:

```csharp
private readonly ObservableGauge<int> _queueDepth;

public OrderMetrics(Func<int> getQueueDepth)
{
    _queueDepth = Meter.CreateObservableGauge(
        "orders.queue.depth",
        getQueueDepth,
        unit: "items",
        description: "Orders waiting to be processed.");
}
```

The callback must be fast and non-blocking — it runs on the scraping thread, so a slow callback delays every scrape. `UpDownCounter` is the right choice when you track the value yourself (increment on start, decrement on finish); `ObservableGauge` is right when the value already lives somewhere else and you just need to expose it.

## Tags and Dimensions

Tags (dimensions) slice a metric by a property — region, endpoint, status code. They are what make a single counter answer "how many errors in EU?" instead of just "how many errors?":

```csharp
var tags = new TagList
{
    { "http.route", "/orders" },
    { "http.status_code", 500 },
    { "region", "eu-west" },
};
_errorCounter.Add(1, tags);
```

Keep tag cardinality low. A tag with unbounded values — user ID, request ID, a full URL with an ID in it — creates one time series per distinct value, and most backends charge or degrade by series count. Tag by route template (`/orders/{id}`), never by the concrete path (`/orders/12345`). ASP.NET Core's built-in meters already do this correctly.

## Built-in ASP.NET Core Meters

ASP.NET Core ships meters you get for free, no code required:

| Meter | Notable instruments |
| --- | --- |
| `Microsoft.AspNetCore.Hosting` | `http.server.request.duration`, `http.server.active_requests` |
| `Microsoft.AspNetCore.Routing` | `aspnetcore.routing.match_attempts` |
| `Microsoft.AspNetCore.Diagnostics` | `aspnetcore.diagnostics.exceptions` |
| `Microsoft.AspNetCore.RateLimiting` | `aspnetcore.rate_limiting.requests`, `...lease_rejected` |
| `Microsoft.AspNetCore.Http.Connections` | `signalr.server.connections.duration` and more |

`http.server.request.duration` is a histogram tagged with `http.route`, `http.request.method`, and `http.response.status_code` — it is the single most useful metric for spotting slow endpoints. These meters appear in your exporter as soon as you add it; there is nothing to enable in the app itself.

## Exporting with OpenTelemetry

The standard path is the OpenTelemetry .NET SDK, which reads your meters and ships them to a backend:

```csharp
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddMeter("MyApp.Orders")
        .AddMeter("Microsoft.AspNetCore.Hosting")
        .AddMeter("Microsoft.AspNetCore.Http.Connections")
        .AddPrometheusExporter()
        .AddOtlpExporter());
```

`AddPrometheusExporter()` exposes a `/metrics` endpoint that Prometheus scrapes; `AddOtlpExporter()` pushes to an OTLP endpoint such as Grafana, Datadog, or the OpenTelemetry Collector. Add each meter by name — including the built-in ASP.NET Core meters — or nothing is exported. For local development, the Prometheus exporter plus a local Prometheus instance is the fastest way to see your numbers.

```csharp
// Map the Prometheus scrape endpoint (after AddPrometheusExporter).
app.MapPrometheusScrapingEndpoint();
```

## Reading the Numbers

A Counter exported to Prometheus becomes a `_total` series you can query with PromQL:

```promql
# Orders per second, by region, over the last 5 minutes.
sum by (region) (rate(orders_placed_total[5m]))

# 95th-percentile request duration for the orders endpoint.
histogram_quantile(0.95,
  sum by (le) (rate(http_server_request_duration_seconds_bucket{http_route="/orders"}[5m])))
```

Histograms are exported as buckets, so percentiles are computed by the backend, not by your app — which is why you record raw durations and let Prometheus or Grafana aggregate them.

## Key Takeaways

- Create one long-lived `Meter` per component and record on `Counter`, `Histogram`, `UpDownCounter`, and `ObservableGauge` instruments.
- Use `Counter` for totals, `Histogram` for distributions, `UpDownCounter` for values you track yourself, and `ObservableGauge` for values sampled from elsewhere.
- Tag by low-cardinality dimensions (route template, status code, region) — never by user ID or concrete URL.
- ASP.NET Core already emits `http.server.request.duration` and friends; add the meters by name to your OpenTelemetry pipeline to export them.
- Export with the OpenTelemetry SDK: Prometheus scraping for local work, OTLP for hosted backends, and compute percentiles from histogram buckets in the backend.
