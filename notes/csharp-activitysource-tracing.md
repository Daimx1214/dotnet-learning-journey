# Distributed Tracing with ActivitySource in .NET

Logs tell you what happened in one process; traces tell you how one request
flowed through many services. .NET's built-in tracing API is
`System.Diagnostics.ActivitySource` / `Activity` — it is what ASP.NET Core,
HttpClient, and EF Core already emit, and OpenTelemetry consumes it. You
instrument once with the BCL types and choose the exporter separately.

## Creating Activities

```csharp
using System.Diagnostics;

public static class Telemetry
{
    public static readonly ActivitySource Source = new("MyApp.Orders", "1.0.0");
}

public async Task PlaceOrderAsync(int orderId)
{
    using Activity? activity = Telemetry.Source.StartActivity("PlaceOrder");
    activity?.SetTag("order.id", orderId);
    activity?.SetTag("order.channel", "web");

    try
    {
        await SaveOrderAsync(orderId);
        activity?.AddEvent(new ActivityEvent("OrderSaved"));
        activity?.SetStatus(ActivityStatusCode.Ok);
    }
    catch (Exception ex)
    {
        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
        throw;
    }
}
```

Key points: one static `ActivitySource` per component (named, versioned),
`StartActivity` returns an `Activity` you dispose to end the span, tags are
searchable key/value pairs, events are timestamped markers inside the span,
and status records success/failure explicitly.

## Cheap When Nobody Is Listening

If no listener is registered (or the sampler says no), `StartActivity`
returns `null` and every `activity?.` call is a no-op. That is why the
null-conditional pattern matters: instrumentation costs almost nothing
until you actually turn tracing on, so libraries can ship it always-on.

## How Context Propagates

Each activity carries a `TraceId` (shared by the whole request) and its own
`SpanId`. When you call another service over HTTP, the framework propagates
the W3C `traceparent` header automatically, e.g.:

```text
traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
```

That is version `00`, a 16-byte trace ID, an 8-byte parent span ID, and
flags `01` meaning "sampled". The receiving service parents its activity
to yours, stitching one tree across processes. `Activity.Current` gives
you the ambient activity inside async code without passing it around.

## Turning It On with OpenTelemetry

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddSource("MyApp.Orders")          // must match the source name
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter());
```

`AddSource` registers an `ActivityListener` for your source; without it your
activities are created but dropped (or not created at all). Sampling is
decided by the listener/SDK — e.g. `ParentBasedSampler` with a ratio — so
you can trace 10% of requests in production and 100% locally.

## Pitfalls

- **Name mismatch:** `AddSource("MyApp")` will not pick up a source named
  `"MyApp.Orders"`; wildcard patterns exist but exact names are clearer.
- **High-cardinality tags:** putting user IDs or full URLs in tags explodes
  storage in the tracing backend; keep tags low-cardinality, put details in
  logs correlated by trace ID.
- **Forgetting to dispose:** an undisposed activity never gets exported
  with a duration. Always `using`.
- **Creating an ActivitySource per call:** it is meant to be a long-lived
  static; per-call instances break listener registration and leak.

## Key Takeaways

- `ActivitySource` + `Activity` is .NET's native span API; OpenTelemetry
  (or Application Insights) listens and exports.
- Null activity when unsampled makes instrumentation nearly free when off.
- W3C `traceparent` propagation links spans across services into one trace.
