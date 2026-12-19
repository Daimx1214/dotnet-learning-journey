# Progressive Delivery in ASP.NET Core

Progressive delivery is the umbrella term for releasing software gradually, with automated checks deciding whether to continue, instead of deploying to everyone at once and hoping. CI/CD gets a build produced and deployed; progressive delivery controls how that build reaches users and what happens when the signals turn bad. Deployment (putting code on servers) and release (exposing it to users) become separate steps.

## The Building Blocks

| Technique | What it controls | Typical use |
| --- | --- | --- |
| Canary release | Percentage of traffic on the new version | Catch regressions under real load with small blast radius |
| Blue-green | Which of two full environments is live | Clean cutover and instant flip-back rollback |
| Feature flags | Whether a behaviour is on, per user/cohort | Ship code dark, enable gradually, kill switch without redeploy |
| Ring deployments | Which group gets it first (internal → early adopters → everyone) | Validate on friendly audiences before the general population |

Each technique limits a different kind of risk. Canaries limit how many requests hit new code. Blue-green limits cutover risk and makes rollback a routing flip. Flags limit feature risk independently of the binary. Rings limit audience risk — your own team and beta users find the embarrassing bugs first.

## How They Compose

In practice they stack. A common flow for an ASP.NET Core service:

1. Deploy the new version to a staging slot (blue-green infrastructure) and run smoke tests.
2. Send internal users to it first (a ring), with the new feature behind a flag that is off by default.
3. Start a canary at 1–5% of production traffic, flag still off, to validate the binary itself: startup, performance, dependency upgrades.
4. Ramp the canary while automated analysis compares error rate and latency against the stable version.
5. At 100% traffic, enable the feature flag gradually by cohort, watching business metrics this time.
6. Remove the flag and the old code path once the feature is fully on — flags left forever become configuration debt.

Notice the two separate ramps: first the version, then the behaviour. If something breaks, you know which ramp caused it, and each has its own rollback: shift traffic back, or flip the flag off.

## Automated Analysis Gates

The "progressive" part only works if promotion decisions are based on data, not optimism. An analysis gate compares the new version against the stable one over a bake window — error rate, p95 latency, saturation, and a business signal such as checkout success — and either promotes, pauses, or rolls back automatically. Tools in this space (for example Argo Rollouts or Flagger on Kubernetes) implement canary steps and metric analysis declaratively, but the principle works with plain load-balancer weights and a script that checks your metrics API.

Gates need version-labelled telemetry to compare like with like. In ASP.NET Core, tag logs, traces, and metrics with the build version (for example via OpenTelemetry resource attributes) so canary and stable signals never mix.

## Prerequisites That Make It Safe

- **Backward-compatible changes:** during a gradual rollout both versions run together, so database schema changes follow expand-and-contract, and APIs must tolerate old and new clients.
- **Fast, boring rollback:** the old version stays running and warm; rollback is a routing or flag change, not a redeploy under pressure.
- **Small, frequent releases:** progressive delivery assumes each change is small enough that a metric shift can be attributed to it.
- **Flag hygiene:** every flag gets an owner and a removal date; stale flags multiply the combinations you are effectively running in production.

## Progressive Delivery vs Plain CI/CD

Plain CI/CD answers "can we build, test, and deploy this change quickly and repeatably?" Progressive delivery adds "how do we expose it to users gradually, measure the impact, and automatically retreat if it hurts?" A team can have excellent CI/CD and still big-bang every release to 100% of users. Progressive delivery is the discipline of shrinking the blast radius of every change and letting production signals, not pre-production tests alone, decide whether a release proceeds.

## What to Measure

Gates are only as good as the signals behind them. A practical starter set, always comparing new vs stable over the same window:

| Signal | Why it matters |
| --- | --- |
| Error rate (5xx and exceptions) | The most direct regression signal |
| p95/p99 latency | Catches slow queries and lock contention early |
| Saturation (CPU, memory, thread pool, connection pool) | Predicts failure before errors appear |
| Dependency health (DB, downstream APIs) | Separates "my release is bad" from "a dependency is down" |
| Business metric (orders, signups, checkout success) | Catches silent breakage that returns HTTP 200 |

If the business metric moves but technical metrics do not, that is still a failed gate — the release is breaking something users care about in a way status codes do not reveal.

## Key Takeaways

- Progressive delivery separates deployment from release and widens exposure in measured steps.
- Canary, blue-green, feature flags, and rings limit different risks and are strongest combined.
- Ramp the version first, then the feature; each ramp needs its own rollback.
- Automated metric gates, version-labelled telemetry, and backward-compatible schema changes are prerequisites, not extras.
