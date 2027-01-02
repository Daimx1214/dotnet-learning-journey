# Blameless Postmortems

A blameless postmortem is a structured review after an incident that focuses on the systems, processes, and conditions that allowed the failure, rather than on blaming the individual who triggered it. The goal is to make the system safer, on the assumption that people acted reasonably given what they knew at the time.

## How It Works

- Write a factual timeline: when the fault started, when it was detected, when mitigation began, and when service recovered.
- Quantify impact: duration, users or requests affected, and error budget consumed.
- Identify contributing factors (missing alerts, unclear runbooks, risky defaults), not a single "root cause" person.
- Ask why each safeguard failed or was absent, and why the actions taken made sense at the time.
- Produce action items with owners and due dates, favouring automation and guardrails over "be more careful".
- Share the document widely so other teams can learn from it.

## Worked Example

- A bad config push starts failing requests at `13:58`; an alert fires at `14:02`, so detection took `4` minutes.
- Mitigation (rolling back the config) completes at `14:47`, so total incident duration is `49` minutes, of which `45` minutes were mitigation after detection.
- Traffic is `12,000` requests/minute and `30%` of requests fail during the incident, so failed requests total about `12,000 x 49 x 0.30 = 176,400`.
- Against a 99.9% monthly SLO with a 43.2-minute downtime budget, a 49-minute full-impact incident would exceed the whole month's budget — here impact was partial (30%), so budget consumption is recorded proportionally.
- Action items might include a config validation check, a canary stage, and an alert on error ratio rather than only on latency.

## Code Sketch

```csharp
public sealed record IncidentTimeline(
    DateTimeOffset StartedAt,
    DateTimeOffset DetectedAt,
    DateTimeOffset MitigatedAt,
    double RequestsPerMinute,
    double FailureRatio)
{
    public TimeSpan TimeToDetect => DetectedAt - StartedAt;
    public TimeSpan TimeToMitigate => MitigatedAt - DetectedAt;
    public TimeSpan TotalDuration => MitigatedAt - StartedAt;

    public double EstimatedFailedRequests =>
        RequestsPerMinute * TotalDuration.TotalMinutes * FailureRatio;
}

var incident = new IncidentTimeline(
    new DateTimeOffset(2027, 1, 2, 13, 58, 0, TimeSpan.Zero),
    new DateTimeOffset(2027, 1, 2, 14, 2, 0, TimeSpan.Zero),
    new DateTimeOffset(2027, 1, 2, 14, 47, 0, TimeSpan.Zero),
    RequestsPerMinute: 12_000,
    FailureRatio: 0.30);

Console.WriteLine($"Detect: {incident.TimeToDetect.TotalMinutes} min");     // 4
Console.WriteLine($"Mitigate: {incident.TimeToMitigate.TotalMinutes} min"); // 45
Console.WriteLine($"Failed: {incident.EstimatedFailedRequests:N0}");        // 176,400
```

- Blameless does not mean accountability-free: action items still need owners and deadlines, and reckless behaviour is handled separately.
- A postmortem written only from memory weeks later will have wrong times; use logs, alerts, and chat records.
- If action items are never tracked to completion, the same incident will recur with a different trigger.

## Key Takeaways

- Focus on contributing system factors, not on the person who touched it last.
- A precise timeline and quantified impact turn opinions into evidence.
- The deliverable is tracked, guardrail-style action items — not a verdict.
