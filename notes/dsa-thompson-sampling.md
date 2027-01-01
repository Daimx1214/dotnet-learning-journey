# Thompson Sampling for Multi-Armed Bandits

Thompson sampling is a strategy for the multi-armed bandit problem, where you repeatedly choose among options (arms) with unknown reward rates and must balance exploiting the best-known arm against exploring uncertain ones. It maintains a probability distribution over each arm's reward rate and, at each step, samples one plausible value from every arm's distribution and plays the arm with the highest sample. Arms that are uncertain sometimes sample high values and get explored automatically, in proportion to their chance of being best.

## How It Works

- For a Bernoulli arm (reward 1 with probability theta, else 0), put a Beta(alpha, beta) prior on theta; Beta(1, 1) is the uniform prior.
- Each round, sample theta_hat_k from Beta(alpha_k, beta_k) for every arm k and play the arm with the largest sample.
- Observe reward r (0 or 1) and update that arm only: alpha += r, beta += (1 - r), so alpha counts successes plus prior and beta counts failures plus prior.
- The posterior mean is alpha / (alpha + beta), and the posterior narrows as observations accumulate.
- Exploration is probability matching: an arm is played with probability equal to the posterior probability that it is the best arm.
- No exploration parameter needs tuning, unlike epsilon-greedy or UCB's confidence width.
- The same idea extends to Gaussian rewards (Normal posterior) and contextual bandits (posterior over model weights).

## Worked Example

Arm A has been played 8 times with 6 successes and 2 failures, so with a Beta(1, 1) prior its posterior is Beta(7, 3): mean = 7/10 = 0.700, variance = (7*3) / (10^2 * 11) = 21/1100 = 0.0191, standard deviation 0.1382. Arm B has 1 success and 7 failures, giving Beta(2, 8): mean = 0.200, variance = 16/1100 = 0.0145, standard deviation 0.1206. A Monte Carlo check with 100,000 paired samples gives P(theta_A > theta_B) = 0.9925, so Thompson sampling plays A about 99.25 percent of the time and still explores B roughly 1 round in 133. That small exploration share is exactly right: B is almost certainly worse, but not provably so, and the occasional B pull keeps its posterior honest. As more A successes arrive, Beta(alpha, beta) tightens further and exploration of B fades on its own.

## Code Sketch

```csharp
// One Thompson sampling round for Bernoulli arms.
// posteriors[k] = (alpha, beta); sample via Gamma variates:
// Beta(a,b) = X / (X + Y) where X~Gamma(a), Y~Gamma(b).
static int ChooseArm((double Alpha, double Beta)[] posteriors, Random rng)
{
    int best = 0;
    double bestSample = -1;
    for (int k = 0; k < posteriors.Length; k++)
    {
        double theta = SampleBeta(posteriors[k].Alpha, posteriors[k].Beta, rng);
        if (theta > bestSample) { bestSample = theta; best = k; }
    }
    return best;
}
// Beta(7,3) mean 0.700 vs Beta(2,8) mean 0.200:
// arm A is chosen about 99.25% of rounds.
```

- Prior choice matters early: Beta(1, 1) is neutral, while an informative prior from historical data speeds convergence but can bias if wrong.
- Non-stationary rewards break the accumulating posterior; discount old counts (multiply alpha and beta by a factor below 1 each round) to track drift.
- Delayed or batched feedback means many rounds may sample from the same posterior, over-exploring one arm; pending-pull adjustments help.

## Key Takeaways

- Thompson sampling plays each arm with probability equal to its posterior chance of being best.
- Beta-Bernoulli conjugacy makes updates trivial: alpha += reward, beta += 1 - reward.
- Exploration shrinks automatically as posteriors concentrate, with no tuning parameter.
- It is a strong default for A/B testing, ad selection, and recommendation exploration.
