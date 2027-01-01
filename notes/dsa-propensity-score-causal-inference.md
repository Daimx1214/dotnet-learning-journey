# Propensity Scores for Causal Inference

In observational data, treated and untreated groups usually differ before treatment even starts, so a raw outcome comparison confounds the treatment effect with pre-existing differences. The propensity score, the probability of receiving treatment given observed covariates, compresses all those differences into one number that can be used to rebalance the groups. It is a workhorse of causal inference in medicine, economics, and product analytics where randomized experiments are impossible.

## How It Works

- Estimate e(x) = P(treated | covariates x), typically with logistic regression or a calibrated machine-learning model, using only pre-treatment covariates.
- The balancing property: among units with the same propensity score, covariate distributions are the same in treated and control groups (if the model is adequate).
- Matching pairs treated units with similar-score controls; stratification compares outcomes within score bands.
- Inverse probability weighting (IPW) weights treated units by 1/e(x) and controls by 1/(1 - e(x)), creating a pseudo-population where treatment is independent of covariates.
- For the average treatment effect on the treated (ATT), treated units get weight 1 and controls get weight e(x) / (1 - e(x)).
- Check covariate balance after adjustment with standardized mean differences (SMD), aiming for absolute values under about 0.1.
- Positivity is required: every unit must have a nonzero chance of either treatment, or weights explode and the effect is not identified for that subgroup.
- Propensity methods adjust only for observed confounders; unmeasured confounding remains a threat that sensitivity analysis should probe.

## Worked Example

A logistic model with logit -1 + 0.04*age gives a 50-year-old a logit of 1.0, so e(x) = 1 / (1 + e^-1) = about 0.731. Now take four units: treated with (y=10, e=0.25), treated with (y=8, e=0.50), control with (y=6, e=0.50), control with (y=4, e=0.25). IPW terms T*y/e - (1-T)*y/(1-e) are 40, 16, -12, and -5.33, averaging to an ATE estimate of about 9.67, far above the raw mean difference of 9 - 5 = 4. The lesson is instability: one treated unit with e = 0.25 counts fourfold, so tiny samples or extreme scores swing the estimate. Balance checking is calmer: if mean age is 52 versus 48 with pooled SD 10, SMD = 0.40 before weighting, and 50.5 versus 50 after weighting gives SMD = 0.05, comfortably balanced.

## Code Sketch

```csharp
double Propensity(double logit) => 1.0 / (1.0 + Math.Exp(-logit));
// Propensity(1.0) approx 0.731

// IPW estimate of the average treatment effect
double IpwAte((int treated, double y, double e)[] rows)
{
    double sum = 0;
    foreach (var (t, y, e) in rows)
        sum += t * y / e - (1 - t) * y / (1 - e);
    return sum / rows.Length;
}
// rows above -> approx 9.67 (unstable: small n, one weight of 4)
```

- Trimming or truncating extreme weights (for example capping at the 99th percentile) trades a little bias for much lower variance; report that you did it.
- Never include post-treatment variables or colliders in the propensity model; adjusting for them can create bias instead of removing it.

## Key Takeaways

- The propensity score summarizes treatment-assignment probability from pre-treatment covariates.
- Matching, stratification, and IPW all use it to restore comparability between groups.
- Balance diagnostics (SMD) and positivity checks are mandatory, not optional decoration.
- Extreme scores make IPW unstable, and unobserved confounding is never fixed by these methods.
