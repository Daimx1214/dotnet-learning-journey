# Differential Privacy

Differential privacy (DP) is a mathematical guarantee that the output of an analysis reveals almost nothing about any single person in the data. It is the standard behind privacy-preserving statistics at the US Census Bureau, Apple, and Google. The guarantee is quantified by epsilon: smaller epsilon means stronger privacy and, unavoidably, more noise in the answer.

## How It Works

- Two datasets are neighbors if they differ in one person's records (add/remove or replace-one, depending on the definition used).
- A randomized mechanism M is epsilon-DP if for every output set S, P(M(D) in S) <= e^epsilon * P(M(D') in S) for all neighboring D, D'.
- The Laplace mechanism answers a numeric query by adding noise drawn from a Laplace distribution with scale b = sensitivity / epsilon.
- Sensitivity is the most the true answer can change when one person is added or removed; a count query has sensitivity 1.
- Randomized response is the local-DP version: each person randomizes their own answer before sending it, so the collector never sees raw data.
- Composition: running k mechanisms with budgets epsilon_1..epsilon_k spends at most the sum under basic composition, so privacy budget is a finite resource to allocate.
- Post-processing immunity: any further computation on a DP output, without touching raw data again, cannot weaken the guarantee.

## Worked Example

For a count query with sensitivity 1 and epsilon = 0.5, the Laplace scale is b = 1 / 0.5 = 2, so the noise has variance 2*b^2 = 8 and standard deviation about 2.83. The probability that the noise stays within plus or minus 2 of the true count is 1 - e^(-2/2) = 1 - e^-1 = about 0.632. For randomized response with epsilon = ln(3) = about 1.099, each person answers truthfully with probability e^epsilon / (1 + e^epsilon) = 3/4 = 0.75. If 60% of responses come back "yes", the unbiased estimate of the true yes rate is (0.60 - 0.25) / (2*0.75 - 1) = 0.35 / 0.50 = 0.70. Four queries at epsilon = 0.5 each compose to a total budget of 2.0.

## Code Sketch

```csharp
// Laplace noise via inverse CDF sampling; u uniform in (-0.5, 0.5)
double LaplaceNoise(Random rng, double sensitivity, double epsilon)
{
    double b = sensitivity / epsilon;
    double u = rng.NextDouble() - 0.5;
    return -b * Math.Sign(u) * Math.Log(1 - 2 * Math.Abs(u));
}

double PrivateCount(int trueCount, Random rng)
    => trueCount + LaplaceNoise(rng, sensitivity: 1, epsilon: 0.5); // b = 2

// Unbiased randomized-response estimate: p = truthful-answer probability
double EstimateYesRate(double observedYes, double p)
    => (observedYes - (1 - p)) / (2 * p - 1); // (0.60, 0.75) -> 0.70
```

- Epsilon is meaningless without stating the neighboring definition and the unit of privacy (one row, one person, one device); always pin these down.
- Clipping contributions per person is essential for sums and means, otherwise sensitivity is unbounded and no finite noise suffices.

## Key Takeaways

- DP bounds how much any one person's presence can change the output distribution, via epsilon.
- Noise scale is sensitivity / epsilon: strong privacy or sensitive queries mean noisy answers.
- Privacy budget composes across queries, so plan the total spend up front.
- Post-processing is free, which makes DP outputs safe to share and analyze further.
