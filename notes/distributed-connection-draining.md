# Connection Draining on Deploys

Connection draining is the graceful-shutdown step where a load balancer stops sending new requests to an instance that is about to be removed, while letting its in-flight requests finish. It prevents deploys and scale-in events from dropping live user requests.

## How It Works

- Mark the instance as draining (or deregister it) so the balancer sends it no new connections or requests.
- Keep the process alive for a drain timeout while existing requests complete normally.
- Track in-flight count; once it reaches zero, the instance can stop immediately without waiting for the full timeout.
- If the timeout expires with requests still running, force-close them — they are likely stuck or very long-lived.
- Long-lived connections (WebSockets, gRPC streams) need an explicit close or migration policy, since they may never drain on their own.

## Worked Example

- A service runs `6` instances behind a balancer, each handling `250` requests/second, for `1500` requests/second total.
- Average request latency is `0.2` seconds, so by Little's law each instance has about `250 x 0.2 = 50` requests in flight, and the fleet has `1500 x 0.2 = 300` in flight.
- If an instance is killed instantly instead of drained, up to ~50 in-flight requests fail, and requests arriving during a 2-second cutover gap add `250 x 2 = 500` more failures if the balancer still routes to it.
- Draining one instance at a time temporarily removes `1 / 6`, about `16.7%`, of fleet capacity, so the remaining instances must have headroom for that.
- A 30-second drain timeout comfortably covers requests whose maximum normal duration is, say, 3 seconds.

## Code Sketch

```csharp
var builder = WebApplication.CreateBuilder(args);

// Give in-flight requests time to finish on shutdown.
builder.WebHost.ConfigureKestrel(options =>
    options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30));

builder.Services.Configure<HostOptions>(options =>
    options.ShutdownTimeout = TimeSpan.FromSeconds(30));

var app = builder.Build();

// Readiness fails first, so the balancer stops sending new work,
// while liveness stays healthy during the drain.
app.MapGet("/health/ready", (IHostApplicationLifetime lifetime) =>
    lifetime.ApplicationStopping.IsCancellationRequested
        ? Results.StatusCode(503)
        : Results.Ok("ready"));

app.MapGet("/", async (CancellationToken ct) =>
{
    await Task.Delay(200, ct);
    return Results.Ok("done");
});

app.Run();
```

- The balancer's deregistration delay and the app's shutdown timeout must agree; if the app exits first, draining does nothing.
- Readiness must flip to failing before the process stops accepting work, and the balancer needs time to observe it.
- Draining does not help if clients pin connections and never reconnect; client retry behaviour matters too.

## Key Takeaways

- Draining trades a short capacity dip for zero dropped requests during deploys.
- Size the drain timeout from your real maximum request duration, not the average.
- Coordinate three timers: readiness propagation, balancer deregistration delay, and process shutdown timeout.
