# EventSource and Diagnostics

## The Problem

Console logging tells you what happened; diagnostics tell you why it is slow. .NET's `EventSource` writes structured events to ETW on Windows and EventPipe on Linux/macOS, with near-zero overhead when nobody is listening. `DiagnosticSource` / `DiagnosticListener` is the in-process counterpart used by ASP.NET Core, HttpClient and Entity Framework Core to expose request and query events to libraries like OpenTelemetry. This note covers both, plus `dotnet-trace` for collecting the data.

## EventSource Basics

Derive from `EventSource`, mark methods with `[Event(id)]`, and call `WriteEvent`:

```csharp
using System.Diagnostics.Tracing;

[EventSource(Name = "Acme-Shop-Orders")]
public sealed class OrderEventSource : EventSource
{
    public static readonly OrderEventSource Log = new();

    [Event(1, Level = EventLevel.Informational, Message = "Order {0} placed for {1:C}")]
    public void OrderPlaced(int orderId, decimal total) => WriteEvent(1, orderId, total);

    [Event(2, Level = EventLevel.Warning, Message = "Order {0} retry {1}")]
    public void OrderRetry(int orderId, int attempt) => WriteEvent(2, orderId, attempt);

    // Start/stop pairs enable duration measurement in tools.
    [Event(3, Level = EventLevel.Informational)]
    public void CheckoutStart(int orderId) => WriteEvent(3, orderId);

    [Event(4, Level = EventLevel.Informational)]
    public void CheckoutStop(int orderId) => WriteEvent(4, orderId);
}
```

Rules that matter: event IDs must be unique within the source; the method signature must match the `WriteEvent` arguments; keep payloads small (strings, ints, longs — avoid complex objects); and check `IsEnabled()` before doing expensive work to build an event payload.

## Collecting with dotnet-trace

```bash
# List providers available on a running process.
dotnet-trace ps

# Collect the Acme source plus the runtime's GC and JIT events for 30 seconds.
dotnet-trace collect --process-id 1234 \
  --providers Acme-Shop-Orders,Microsoft-Windows-DotNETRuntime:0x1:4 \
  --duration 00:00:30 --output trace.nettrace

# Convert to a speedscope flame graph for analysis.
dotnet-trace convert trace.nettrace --format speedscope
```

Provider filter syntax is `Name:Keywords:Level`, e.g. `Microsoft-Windows-DotNETRuntime:0x1:4` enables GC keyword (`0x1`) at Informational level (`4`). The built-in runtime source emits GC, JIT, exception, contention and thread-pool events — the first place to look for a slow app.

## DiagnosticSource and DiagnosticListener

`DiagnosticSource` is for in-process subscribers: libraries write events, and observers subscribe without the library knowing about them. ASP.NET Core writes `Microsoft.AspNetCore.Hosting.HttpRequestIn.Start` / `.Stop`, HttpClient writes `System.Net.Http.HttpRequestOut`, and EF Core writes `Microsoft.EntityFrameworkCore.Database.Command.CommandExecuting`.

```csharp
using System.Diagnostics;

// Subscribing to everything named "Microsoft.AspNetCore.Hosting.HttpRequestIn".
var listener = new DiagnosticListenerObserver();

sealed class DiagnosticListenerObserver : IObserver<DiagnosticListener>
{
    public void OnNext(DiagnosticListener listener)
    {
        if (listener.Name == "Microsoft.AspNetCore.Hosting.HttpRequestIn")
            listener.Subscribe(new RequestObserver());
    }
    public void OnError(Exception error) { }
    public void OnCompleted() { }
}

sealed class RequestObserver : IObserver<KeyValuePair<string, object?>>
{
    public void OnNext(KeyValuePair<string, object?> evt)
    {
        if (evt.Key.EndsWith(".Stop"))
            Console.WriteLine($"Request finished: {evt.Key}");
    }
    public void OnError(Exception error) { }
    public void OnCompleted() { }
}

// One subscription covers all current and future listeners.
DiagnosticListener.AllListeners.Subscribe(listener);
```

## EventSource vs DiagnosticSource

| Aspect | EventSource | DiagnosticSource |
|--------|-------------|------------------|
| Audience | Out-of-process tools (dotnet-trace, PerfView, Application Insights) | In-process libraries (OpenTelemetry, custom APM) |
| Transport | ETW / EventPipe | Direct method calls in the same process |
| Overhead when unobserved | Near zero | Near zero (no subscribers means no work) |
| Payload | Primitive types, fixed schema | Arbitrary objects, ad-hoc schema |
| Typical use | Your own app's custom events, GC/JIT tracing | Consuming framework events (HTTP, EF Core) |

## Key Takeaways

- `EventSource` writes structured events to ETW/EventPipe with near-zero overhead when nobody listens; use it for your own application's custom events.
- Event IDs must be unique, payloads should be primitives, and check `IsEnabled()` before expensive payload work.
- `dotnet-trace collect --providers <Name>` captures events from a running process; the runtime provider (`Microsoft-Windows-DotNETRuntime`) covers GC, JIT and contention.
- `DiagnosticSource` is the in-process channel: ASP.NET Core, HttpClient and EF Core publish request, HTTP and SQL events on it for libraries like OpenTelemetry.
- Subscribe via `DiagnosticListener.AllListeners` and filter by listener name; each `.Start` event has a matching `.Stop` for duration measurement.
