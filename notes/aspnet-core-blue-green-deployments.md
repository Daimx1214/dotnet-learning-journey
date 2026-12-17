# Blue-Green Deployments for ASP.NET Core

Blue-green deployment keeps two identical production environments, traditionally called blue and green. One serves live traffic while the other is idle. You deploy the new version to the idle environment, verify it there, and then switch traffic over. If something is wrong, switching back is a routing change rather than a redeploy.

## How the Switch Works

The traffic switch is done by whatever sits in front of the app: a load balancer, a reverse proxy, DNS, or a platform feature such as Azure App Service deployment slots, where swapping slots exchanges the production and staging hostnames. Because both environments are already running and warmed up, the cutover itself takes seconds and there is no window where users hit a half-updated application.

```bash
az webapp deployment source config-zip \
  --resource-group rg-shop \
  --name shop-api \
  --slot green \
  --src ./publish.zip

curl -f https://shop-api-green.azurewebsites.net/health

az webapp deployment slot swap \
  --resource-group rg-shop \
  --name shop-api \
  --slot green \
  --target-slot production
```

## The Database Problem

The application tier is easy to duplicate; the database usually is not. During the switch, both versions may run against the same database, so schema changes must be backward compatible. The standard approach is expand-and-contract: first add the new column (nullable) and deploy code that writes both old and new shapes, then backfill, and only in a later release drop the old column. A migration that renames or drops a column in the same release as the code change will break whichever environment is still on the old version — including your rollback path.

## Rollback and Its Limits

Rollback is fast because the old environment is untouched: swap back and traffic returns to the previous version. But rollback only undoes code, not data. If the new version wrote records in a new format, sent emails, or charged cards, swapping back does not reverse those effects. That is why the verification step on the idle environment matters: run smoke tests and synthetic requests against green before real users ever reach it.

For example, suppose the new build has a bug that returns HTTP 500 on checkout. With an in-place deployment, you would redeploy the old build and wait several minutes while checkout is down. With blue-green, you detect the error rate spike after the swap and swap back in under a minute — the old version was never stopped. The cost is running double infrastructure, at least during the deployment window.

## Blue-Green vs. Canary

A canary release sends a small percentage of traffic (say 5%) to the new version and ramps up gradually, which limits the blast radius of a bug that only appears under real load. Blue-green switches 100% at once but is simpler and gives an instant, clean rollback. Many teams combine them: blue-green environments with a weighted traffic shift between them.

Before the swap, warm the idle environment up: ASP.NET Core apps pay a first-request cost for JIT compilation, connection pool creation, and cache filling. A health endpoint that also touches the database and other dependencies makes a good smoke target, because a process that merely started is not proof the new version can serve real traffic:

```csharp
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
```

A practical pre-swap checklist looks like this:

- The new build is deployed to the idle slot and reports the expected version.
- Readiness health checks pass, including database connectivity.
- Smoke tests cover the critical paths: sign-in, the main read, and one write.
- Background jobs and timers are disabled on the idle slot, so they do not run twice.
- Dashboards and alerts are watched for the first minutes after the swap.

That last point about background work is easy to miss: if both environments run the same scheduled job or queue consumer, work can be processed twice during the overlap. Slot-specific settings (for example, a `RUN_JOBS=false` setting on the idle slot) prevent it.

## Key Takeaways

- Two identical environments let you deploy, verify, and switch traffic with near-zero downtime.
- Rollback is a routing change, but it cannot undo data the new version already wrote.
- Schema changes must be backward compatible (expand-and-contract) because both versions share the database.
- The trade-off is double infrastructure cost during deployments versus much safer releases.
