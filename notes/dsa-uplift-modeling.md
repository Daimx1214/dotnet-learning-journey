# Uplift Modeling: Predicting Who Treatment Actually Helps

Uplift modeling estimates the causal effect of a treatment (an ad, a discount, a retention offer) on each individual, rather than just predicting who will convert. The distinction matters because some people convert anyway, some never convert, and only the persuadables change behavior because of the treatment. Targeting by uplift spends the treatment budget where it actually causes incremental outcomes.

## How It Works

- Run a randomized experiment: assign treatment T or control C at random and record the outcome Y for each unit.
- Uplift for a unit with features x is tau(x) = P(Y=1 | x, T) - P(Y=1 | x, C), the difference in outcome probability with and without treatment.
- The two-model (T-learner) approach trains one classifier on treated units and another on controls, then subtracts their predictions.
- Single-model approaches include the S-learner (treatment as a feature) and transformed-outcome methods that build a regression target whose expectation equals uplift.
- Because individual uplift is never directly observed (each unit gets only one assignment), evaluation uses grouped metrics such as the Qini curve or AUUC on held-out randomized data.
- Targeting rule: treat units with the highest predicted tau(x), especially when tau(x) exceeds the treatment cost per unit.
- Negative uplift segments exist: treatment can annoy some users into churning, and the model should keep treatment away from them.

## Worked Example

In a randomized campaign, the treatment group converts 120 of 1000 users (12.0 percent) and the control group converts 80 of 1000 (8.0 percent). Overall uplift = 0.12 - 0.08 = 0.04, i.e. 4.0 percentage points, a 50 percent relative lift over the 8 percent baseline. The number needed to treat is 1 / 0.04 = 25: treating 25 users yields one extra conversion on average. Splitting by segment shows why targeting matters:

- Segment X: treatment 90/500 = 18.0 percent, control 50/500 = 10.0 percent, uplift = 8.0 percentage points.
- Segment Y: treatment 30/500 = 6.0 percent, control 30/500 = 6.0 percent, uplift = 0.0 percentage points.

Treating everyone averages 4 points of uplift, but treating only segment X doubles the per-user effect to 8 points and wastes nothing on segment Y, whose members convert at the same rate with or without treatment. A response model would likely target likely converters in both segments and miss this entirely.

## Code Sketch

```csharp
// Uplift from randomized experiment counts.
static double Uplift(int treatConv, int treatN, int ctrlConv, int ctrlN)
{
    double pT = (double)treatConv / treatN;
    double pC = (double)ctrlConv / ctrlN;
    return pT - pC;
}
// Overall: Uplift(120, 1000, 80, 1000) = 0.04
// Segment X: Uplift(90, 500, 50, 500) = 0.08
// Segment Y: Uplift(30, 500, 30, 500) = 0.00
// Number needed to treat overall = 1 / 0.04 = 25
```

- Uplift models need randomized training data; observational data confounds treatment assignment with user intent and biases tau(x).
- Effect sizes are small relative to outcome noise, so uplift modeling needs much larger samples than plain response modeling.
- Validate with Qini/AUUC on held-out randomized data, never with accuracy or AUC on outcomes.

## Key Takeaways

- Uplift tau(x) = P(Y | x, T) - P(Y | x, C) targets persuadables, not just likely converters.
- Overall uplift in the example is 4.0 percentage points, but segment X gives 8.0 and segment Y gives 0.0, so targeting doubles efficiency.
- T-learner, S-learner, and transformed-outcome methods are the standard estimators.
- Randomized data and Qini-style evaluation are non-negotiable for credible uplift estimates.
