# Chaos Engineering Basics

Chaos engineering is the practice of deliberately injecting failures into a system to verify it behaves the way you think it does. The goal is not to break things for fun; it is to find weaknesses in a controlled experiment instead of during a real incident at 3 a.m.

## Start With a Steady-State Hypothesis

Every experiment begins by defining what "normal" looks like in measurable terms — for example, "checkout success rate stays above 99% and p95 latency stays under 500 ms" — and then hypothesising that this steady state will hold when a specific failure is injected. If the hypothesis fails, you have found a weakness. Without a measurable steady state, an experiment produces only anecdotes.

## Limit the Blast Radius

Blast radius is how much damage an experiment can do if it goes wrong. Keep it small at first:

- Start in staging, then move to production only with tiny scope (one instance, a small percentage of traffic, off-peak hours).
- Inject one failure at a time so cause and effect stay clear.
- Have an **abort condition** defined in advance — for example, "stop immediately if error rate exceeds 2% or a customer-impacting alert fires" — and a kill switch that ends the experiment instantly.
- Tell the on-call team before you start, so a planned experiment is not mistaken for a real incident.

Production experiments sound scary, but staging rarely matches production's scale, data, and traffic patterns. The discipline is in the small blast radius and the abort switch, not in avoiding production entirely.

## Common Fault Injections

- **Latency**: add artificial delay to a dependency call to test timeouts, retries, and circuit breakers.
- **Errors**: make a dependency return 500s to verify fallbacks and graceful degradation.
- **Kill an instance**: terminate a server or pod to confirm load balancing, health checks, and autoscaling actually replace it.
- **Resource pressure**: consume CPU or memory to see how the system behaves near its limits.
- **Clock and network faults**: packet loss or a partitioned dependency, for systems that claim to tolerate them.

## Game Days

A game day is a scheduled team exercise built around one or more experiments: pick a scenario ("the payment provider is down"), inject the fault, and let the team respond as if it were real — dashboards, runbooks, communication and all. Game days test the humans and the process, not just the code, and they reliably surface stale runbooks and missing alerts. Afterwards, write up what was learned and turn every surprise into a fix or a follow-up experiment.

```text
Experiment template:
  Hypothesis:  p95 latency stays < 500 ms if one API instance dies.
  Fault:       terminate 1 of 6 instances in production, off-peak.
  Abort if:    error rate > 2% for 2 minutes, or on-call calls stop.
  Observe:     error rate, p95 latency, autoscaler replacement time.
  Result:      hypothesis held / failed + what we will fix.
```

## Tooling and Where to Start

You do not need a platform to begin. Killing a pod with `kubectl delete pod`, adding latency with a proxy or a Polly fault-injection policy in a test environment, or stopping a dependency container in staging all count as experiments. Dedicated tools (Chaos Mesh, Litmus, Azure Chaos Studio, AWS Fault Injection Service) add scheduling, safety controls, and reporting once the practice matures.

A sensible first experiment for most teams: terminate one application instance during business hours in staging and verify health checks remove it from rotation, in-flight requests fail or retry cleanly, and a replacement starts without manual help. That single test exercises load balancing, readiness probes, and deployment automation at once.

## Key Takeaways

- Define a measurable steady state and a hypothesis before injecting any fault.
- Keep the blast radius small: staging first, then tiny production scope with a kill switch and pre-agreed abort conditions.
- Inject realistic faults — latency, errors, instance death — one at a time.
- Run game days to exercise the team and runbooks, and convert every surprise into a fix.
