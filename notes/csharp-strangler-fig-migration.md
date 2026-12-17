# The Strangler Fig Pattern for Legacy Migration

Named after the strangler fig tree that grows around a host tree and eventually replaces it, this pattern migrates a legacy system incrementally instead of in one risky rewrite. New functionality is built in the new system, traffic is routed to it piece by piece, and the old system shrinks until it can be switched off.

## Why Not a Big-Bang Rewrite

Rewrites fail because the old system encodes years of edge cases that nobody documented, and the business cannot pause while the new one catches up. A rewrite that takes a year delivers nothing until the end, by which time requirements have moved. Strangler fig migration delivers value at each step and keeps a working system in production the whole time.

## The Facade in Front

The enabling piece is a routing layer — a reverse proxy such as YARP in .NET — placed in front of both systems. At first it forwards everything to the legacy app. As each feature is rebuilt, a route is added that sends that slice of traffic to the new service:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();
app.MapReverseProxy();
app.Run();
```

```json
{
  "ReverseProxy": {
    "Routes": {
      "orders-new": {
        "ClusterId": "new-system",
        "Match": { "Path": "/api/orders/{**catch-all}" }
      },
      "legacy-fallback": {
        "ClusterId": "legacy-system",
        "Match": { "Path": "/{**catch-all}" }
      }
    },
    "Clusters": {
      "new-system": {
        "Destinations": { "d1": { "Address": "https://new.internal/" } }
      },
      "legacy-system": {
        "Destinations": { "d1": { "Address": "https://legacy.internal/" } }
      }
    }
  }
}
```

Because clients only ever talk to the facade, moving a route is invisible to them, and rolling back a bad slice is just a configuration change.

## Data Is the Hard Part

Routing is easy compared with data. Both systems often need the same records during migration, so strategies include having the new system read from the legacy database at first, synchronising changes with events or change data capture, or migrating one bounded area of data at a time along with its feature. What you must avoid is two systems independently writing the same data with no reconciliation — that produces drift that is painful to repair.

A sensible order is to migrate low-risk, high-value slices first: a read-heavy reporting endpoint before the payment flow. Suppose the legacy app has 40 feature areas and the team migrates 2 per month; that is 20 months to full replacement, which sounds slow — but every month the riskiest remaining legacy surface shrinks, and the project can stop at any point with a coherent, working system.

## Key Takeaways

- Replace the legacy system slice by slice behind a facade instead of rewriting it all at once.
- A reverse proxy like YARP makes each cutover a small, reversible routing change.
- Shared data needs an explicit strategy; dual writes without reconciliation cause drift.
- Migrate low-risk, high-value features first so the project delivers value continuously.
