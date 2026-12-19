# Kubernetes Health Probes for ASP.NET Core

Kubernetes does not guess whether your ASP.NET Core app is healthy; it asks, through probes. There are three kinds, and mixing up their jobs is one of the most common ways to turn a small outage into a restart loop.

## The Three Probes

| Probe | Question it answers | What Kubernetes does on failure |
| --- | --- | --- |
| Startup | Has the app finished starting? | Keeps waiting; other probes are disabled until it passes |
| Liveness | Is the process still alive and not deadlocked? | Restarts the container |
| Readiness | Should this pod receive traffic right now? | Removes the pod from the Service endpoints (no restart) |

The distinction that matters: liveness failure means "kill and restart me", readiness failure means "stop sending me traffic but leave me alone". A pod that is temporarily unable to reach its database should usually fail readiness, not liveness, because restarting it will not fix the database.

## Separate Endpoints in ASP.NET Core

ASP.NET Core health checks support tags, which map neatly onto separate endpoints. Register a cheap self check for liveness and dependency checks for readiness:

```csharp
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" })
    .AddDbContextCheck<AppDbContext>("database", tags: new[] { "ready" });

var app = builder.Build();

// Liveness: only proves the process can respond. No dependencies.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

// Readiness: dependencies must be reachable before traffic arrives.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
```

`AddDbContextCheck` comes from the `AspNetCore.HealthChecks.EntityFrameworkCore` package; the built-in framework provides the health-check infrastructure and the endpoint mapping.

## Wiring the Probes in Kubernetes

```yaml
startupProbe:
  httpGet: { path: /health/live, port: 8080 }
  failureThreshold: 30
  periodSeconds: 2        # up to ~60s for a slow first start
livenessProbe:
  httpGet: { path: /health/live, port: 8080 }
  periodSeconds: 10
  failureThreshold: 3     # restart after ~30s of failures
readinessProbe:
  httpGet: { path: /health/ready, port: 8080 }
  periodSeconds: 5
  failureThreshold: 3     # leave endpoints after ~15s of failures
```

`periodSeconds` is how often the probe runs, `failureThreshold` is how many consecutive failures count as failed, and `timeoutSeconds` caps how long one probe attempt may take. The startup probe exists so a slow-starting app (EF Core migrations, cache warm-up, JIT) is not killed by the liveness probe before it ever becomes ready; while the startup probe has not yet succeeded, liveness and readiness probes do not run.

## The Classic Mistake: Liveness Depending on the Database

If the liveness endpoint checks the database and the database goes down, every pod fails liveness at once, Kubernetes restarts all of them, they come back up, fail again, and restart forever — a restart loop that also destroys any chance of graceful degradation and adds load to the recovering database. The same applies to any external dependency: liveness should depend only on the process itself. Readiness is the place for dependencies, because failing readiness just sheds traffic until the dependency recovers.

Two related traps: making readiness so strict that a minor dependency blip removes every pod from the Service (leaving zero endpoints and total downtime instead of degraded service), and making health endpoints expensive — a readiness check that runs heavy queries every few seconds across many pods can itself load the database.

## Tuning Notes

- Give startup enough total time (`failureThreshold × periodSeconds`) for your slowest legitimate start, including image pull is not counted — the probe clock starts when the container starts.
- Keep liveness tolerant: it exists to catch deadlocks and wedged processes, not brief GC pauses or CPU spikes.
- During rolling updates, readiness is what prevents traffic hitting a pod that is up but not yet warmed; a small `readiness` delay after start can help caches fill.
- On shutdown, Kubernetes sends SIGTERM and removes the pod from endpoints; ASP.NET Core's host handles graceful shutdown, but in-flight requests need `terminationGracePeriodSeconds` long enough to finish.

## Key Takeaways

- Liveness = restart me; readiness = stop sending traffic; startup = wait for me to finish booting.
- Liveness must not check databases or other external dependencies, or an outage becomes a restart loop.
- Use health-check tags to expose separate `/health/live` and `/health/ready` endpoints.
- Tune `periodSeconds` and `failureThreshold` together; their product is your detection time.
