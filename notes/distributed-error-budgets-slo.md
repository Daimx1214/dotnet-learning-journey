# SLO Error Budgets

An error budget is the amount of unreliability a service is allowed under its service-level objective (SLO). If the SLO is 99.9% successful requests over 30 days, the remaining 0.1% is the budget the team can spend on deploys, experiments, and incidents before it must stop and focus on reliability.

## How It Works

- Define an SLI (service-level indicator), such as the ratio of successful requests, and an SLO target for it over a rolling window.
- The error budget is `100% - SLO`: the failure allowance for that window.
- Track budget consumption and burn rate — how fast the budget is being spent relative to the window.
- Agree policy in advance: while budget remains, ship features; when it is exhausted, freeze risky changes and prioritise reliability work.
- Alert on burn rate (for example, spending budget 2x too fast) rather than only on total exhaustion.

## Worked Example

- SLO: `99.9%` availability over `30` days, so the error budget is `0.1%`.
- In time terms, 30 days is `30 x 24 x 60 = 43,200` minutes, so the budget allows `43,200 x 0.001 = 43.2` minutes of downtime in the window.
- Tightening the SLO to `99.95%` halves the budget to `21.6` minutes.
- In request terms, a service handling `10,000,000` requests in the window may fail `10,000,000 x 0.001 = 10,000` of them.
- A burn rate of `2x` (failing at twice the sustainable rate) exhausts a 30-day budget in `30 / 2 = 15` days.

## Code Sketch

```csharp
public sealed record ErrorBudget(
    double SloTarget, TimeSpan Window, long TotalRequests, long FailedRequests)
{
    public double AllowedFailureRatio => 1.0 - SloTarget;

    public double ObservedFailureRatio =>
        TotalRequests == 0 ? 0 : (double)FailedRequests / TotalRequests;

    public double BudgetRemainingRatio =>
        AllowedFailureRatio == 0
            ? 0
            : 1.0 - ObservedFailureRatio / AllowedFailureRatio;

    public double BurnRate =>
        AllowedFailureRatio == 0
            ? 0
            : ObservedFailureRatio / AllowedFailureRatio;
}

// 99.9% SLO, 10M requests, 4,000 failures:
// allowed ratio 0.001, observed 0.0004, burn rate 0.4,
// so 60% of the budget remains.
var budget = new ErrorBudget(0.999, TimeSpan.FromDays(30), 10_000_000, 4_000);
Console.WriteLine($"Burn rate: {budget.BurnRate:F2}x");
Console.WriteLine($"Budget remaining: {budget.BudgetRemainingRatio:P0}");
```

- An SLO set at 100% leaves no budget and no room to ship; targets should reflect what users actually need.
- Budgets measured only on availability ignore slow-but-successful responses; latency SLIs may need their own budget.
- The policy only works if the team genuinely pauses feature work when the budget is gone.

## Key Takeaways

- The error budget turns reliability into a measurable, spendable allowance.
- 99.9% over 30 days means 43.2 minutes of downtime or 0.1% failed requests.
- Burn-rate alerts catch fast budget consumption before it is fully spent.
