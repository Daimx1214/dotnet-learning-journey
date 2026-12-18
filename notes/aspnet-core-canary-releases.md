# Canary Releases in ASP.NET Core

A canary release sends a new version to a small slice of real traffic first, watches it closely, and only then widens the rollout. The name comes from the canary in a coal mine: if something is wrong, the small group shows it before everyone is affected.

## How a Canary Rollout Progresses

A typical progression might be 1% of traffic, then 5%, 25%, 50%, and finally 100%, with a pause at each step. The pauses matter more than the percentages: each step needs enough requests and enough time to reveal problems that only appear under real load, real data, or specific user behaviour. Routing is usually done by the load balancer, an ingress controller, or a service mesh, which can split traffic by weight, by header, or by user cohort (for example, internal users first, then a region).

## Metrics Gates and Automated Rollback

Promotion from one step to the next should depend on metrics, not on someone watching a dashboard and feeling optimistic. Common gates compare the canary against the stable version over the same window:

| Signal | Example gate |
| --- | --- |
| Error rate (5xx) | Canary no more than 0.5 percentage points above stable |
| p95 latency | Canary within 10% of stable |
| Saturation | CPU/memory not trending toward the limit |
| Business signal | Checkout success rate not dropping |

If a gate fails, automated rollback shifts traffic back to the stable version immediately. Rollback must be fast and boring: because the old version is still running, it is just a routing change, not a redeploy. Database changes complicate this, so schema changes should be backward compatible during the rollout (expand first, contract later).

## Canary vs Blue-Green

Blue-green deployment runs two full environments and flips all traffic at once; rollback is flipping back. A canary is gradual, so a bad release hurts fewer users, but it runs two versions side by side for longer, which means APIs, caches, and database schemas must tolerate both versions at the same time. Blue-green gives a cleaner cutover; canary gives a smaller blast radius.

## Feature Flags vs Canary

These solve different problems and are often combined. A canary controls **which version of the code** receives traffic. A feature flag controls **whether a behaviour is enabled** inside one version, per user or cohort. Flags let you ship code dark and enable it gradually without redeploying, and they make rollback instant. But flags do not protect you from a bad binary, a broken dependency upgrade, or a performance regression outside the flagged path — that is what the canary catches.

```csharp
// A flag check inside the new version: behaviour can be turned off
// instantly, even while the canary keeps receiving traffic.
if (await featureManager.IsEnabledAsync("NewCheckout"))
{
    return await newCheckout.ProcessAsync(order);
}
return await legacyCheckout.ProcessAsync(order);
```

## What to Watch During the Bake Period

Each step needs a bake period long enough for slow-burning problems to surface: memory leaks, connection-pool exhaustion, cache stampedes, and background jobs that only run hourly. A canary that looks healthy for five minutes can still be leaking memory that kills it in two hours. Tag logs, traces, and metrics with the version so canary signals can be separated from stable signals; without that label, the comparison gates have nothing clean to compare.

Also watch for version-skew effects: a canary writing data in a new format that the stable version then misreads, or a shared cache filled with entries only the new version understands. These failures appear in the stable version's metrics, not the canary's, which is another reason to compare both sides.

## Key Takeaways

- Start with a small traffic percentage and widen in steps, pausing long enough at each step to collect meaningful signals.
- Promote or roll back based on automated metric gates comparing canary vs stable, not gut feeling.
- Keep the old version running so rollback is a routing change, and keep schema changes backward compatible during rollout.
- Feature flags control behaviour inside a version; canaries control which version gets traffic — use both.
