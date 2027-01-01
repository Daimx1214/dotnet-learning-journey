# Survival Analysis and the Kaplan-Meier Estimator

Survival analysis studies time until an event: death, churn, machine failure, or loan default. Its defining complication is censoring, where a subject leaves the study or the study ends before the event happens, so we know only that they survived at least that long. The Kaplan-Meier estimator is the standard nonparametric way to estimate the survival curve S(t) = P(T > t) while handling censored observations correctly.

## How It Works

- For each distinct event time t_i, record n_i subjects still at risk just before t_i and d_i events occurring at t_i.
- The conditional survival probability through t_i is (1 - d_i / n_i): the fraction of those at risk who do not have the event then.
- Kaplan-Meier multiplies these conditional probabilities: S(t) = product over event times t_i <= t of (1 - d_i / n_i), producing a step function that drops only at event times.
- Censored subjects stay in the risk set until their censoring time, then leave without causing a drop.
- Greenwood's formula estimates the variance: Var(S(t)) = S(t)^2 * sum over event times of d_i / (n_i * (n_i - d_i)).
- Median survival is the smallest t where S(t) <= 0.5, and may be undefined if the curve never falls that low.
- The log-rank test compares two Kaplan-Meier curves; Cox proportional hazards extends the idea to covariate effects on hazard.

## Worked Example

Start with 10 subjects. At t=2, 1 event among 10 at risk: S = 1 - 1/10 = 0.900. At t=3, 2 events among 9 at risk (one censored subject also leaves after t=3): factor 1 - 2/9 = 0.778, so S = 0.900 * 0.778 = 0.700. At t=5, 1 event among 6 at risk: factor 0.833, S = 0.583. At t=8, 2 events among 4 at risk: factor 0.500, S = 0.292. Median survival is therefore t=8, the first time S falls to or below 0.5. Greenwood's sum is 1/(10*9) + 2/(9*7) + 1/(6*5) + 2/(4*2) = about 0.326, so Var(S(8)) = 0.292^2 * 0.326 = about 0.0277 and the standard error is about 0.167, a reminder that tail estimates from few at-risk subjects are noisy.

## Code Sketch

```csharp
// Kaplan-Meier from (time, events, atRisk) rows at each event time
List<(double t, double s)> KaplanMeier(
    IEnumerable<(double t, int d, int n)> rows)
{
    var curve = new List<(double, double)>();
    double s = 1.0;
    foreach (var (t, d, n) in rows.OrderBy(r => r.t))
    {
        s *= 1.0 - (double)d / n;
        curve.Add((t, s));
    }
    return curve;
}
// (2,1,10),(3,2,9),(5,1,6),(8,2,4) -> S: 0.900, 0.700, 0.583, 0.292
```

- Censoring must be non-informative: if subjects drop out because they are about to have the event, Kaplan-Meier overestimates survival.
- Competing risks (for example, death from another cause) need cumulative incidence functions; treating competing events as ordinary censoring biases results upward.

## Key Takeaways

- Kaplan-Meier estimates S(t) as a product of conditional survival fractions at event times.
- Censored subjects contribute information while observed, then exit the risk set without a step down.
- Greenwood's formula quantifies uncertainty, which grows sharply as the risk set shrinks.
- It is the descriptive foundation; log-rank tests and Cox models build comparisons and covariate adjustment on top.
