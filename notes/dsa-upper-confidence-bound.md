# Upper Confidence Bound (UCB) for Bandits

Upper Confidence Bound is a deterministic bandit strategy built on optimism in the face of uncertainty: always play the arm whose plausible best-case reward is highest. Each arm's score adds an exploration bonus to its observed mean, and the bonus shrinks as the arm is played more. UCB1 is the classic form and comes with logarithmic regret guarantees, meaning total lost reward grows only like log(t) over t rounds.

## How It Works

- Track for each arm k its pull count n_k and mean reward x_bar_k.
- At round t, score each arm as UCB_k = x_bar_k + sqrt(2 * ln(t) / n_k), where ln is the natural logarithm.
- Play the arm with the highest UCB score; ties can be broken arbitrarily.
- The bonus sqrt(2 * ln(t) / n_k) is a confidence radius: rarely played arms get a large bonus, frequently played arms a small one.
- Because ln(t) grows slowly, an arm that is never played sees its bonus grow until it eventually gets tried again.
- Unplayed arms have n_k = 0 and infinite bonus, so UCB1 plays every arm once before exploiting.
- The constant 2 inside the square root can be tuned as an exploration parameter c: UCB_k = x_bar_k + c * sqrt(ln(t) / n_k).

## Worked Example

At round t = 100, so ln(t) = 4.6052, three arms have these histories:

- Arm A: mean 0.60 over n = 40 pulls. Bonus = sqrt(2*4.6052/40) = sqrt(0.2303) = 0.4799. UCB = 1.0799.
- Arm B: mean 0.55 over n = 10 pulls. Bonus = sqrt(2*4.6052/10) = sqrt(0.9210) = 0.9597. UCB = 1.5097.
- Arm C: mean 0.70 over n = 50 pulls. Bonus = sqrt(2*4.6052/50) = sqrt(0.1842) = 0.4292. UCB = 1.1292.

UCB picks arm B, even though C has the best observed mean, because B's estimate rests on only 10 pulls and could plausibly be the true best. Note the scores exceed 1 even though rewards lie in [0, 1]; the bound is an optimistic index, not a probability. If B disappoints, its mean falls and its bonus shrinks, so C takes over; if B keeps paying off, it becomes the exploited arm.

## Code Sketch

```csharp
// UCB1 score for one arm at round t.
static double UcbScore(double mean, int pulls, int t)
{
    if (pulls == 0) return double.PositiveInfinity;
    return mean + Math.Sqrt(2.0 * Math.Log(t) / pulls);
}

// Pick the arm with the highest UCB score.
static int ChooseArm(double[] means, int[] pulls, int t) =>
    Enumerable.Range(0, means.Length)
              .MaxBy(k => UcbScore(means[k], pulls[k], t));
// t=100: A=1.0799, B=1.5097, C=1.1292 -> arm B is chosen.
```

- UCB1's bonus is conservative in practice; smaller exploration constants often perform better when reward gaps are large.
- Rewards should be bounded or scaled to [0, 1] for the standard bonus to be calibrated; unbounded rewards need variance-aware variants such as UCB-V.
- Like Thompson sampling, vanilla UCB assumes stationary rewards; sliding-window or discounted UCB handles drift.

## Key Takeaways

- UCB score = observed mean + sqrt(2 * ln(t) / n_k): exploit the mean, explore via the bonus.
- Under-sampled arms get explored automatically, and every arm is retried eventually because ln(t) keeps growing.
- In the example, arm B (mean 0.55, n = 10) beats arm C (mean 0.70, n = 50) on optimism: 1.5097 vs 1.1292.
- UCB is deterministic and tuning-light, while Thompson sampling explores probabilistically and often wins empirically.
