# Multi-Armed Bandits: Epsilon-Greedy vs UCB

A multi-armed bandit is the simplest form of the explore-exploit dilemma: you repeatedly choose among options ("arms") with unknown reward rates, and every pull both earns reward and gives information. It models A/B testing, ad selection, and recommendation slots where there is no state, only choices.

## How It Works

Each arm `a` has an unknown true mean reward. After pulling it `n_a` times we have a sample mean `Q(a)`. Two classic strategies decide the next pull:

- **Epsilon-greedy:** with probability `1 - epsilon` pull the arm with the best sample mean (exploit); with probability `epsilon` pull a uniformly random arm (explore). Simple, but exploration is blind: it wastes pulls on arms already known to be bad, and it explores just as much late as early unless epsilon is decayed.
- **UCB (Upper Confidence Bound):** pull the arm maximizing an optimistic estimate:

```text
UCB(a) = Q(a) + sqrt( 2 * ln(t) / n_a )
```

where `t` is the total number of pulls so far. The bonus term is large for rarely pulled arms and shrinks as `n_a` grows, while `ln(t)` slowly re-inflates the bonus of arms that have been neglected. UCB explores exactly the arms whose uncertainty could plausibly make them the best, and needs no epsilon to tune. Unpulled arms have an infinite bonus, so each arm is tried once first.

## Worked Example

Three arms after `t = 17` total pulls:

| Arm | Pulls n | Sample mean Q | Bonus sqrt(2 ln 17 / n) | UCB |
|-----|---------|---------------|--------------------------|-----|
| A | 10 | 0.60 | sqrt(5.666 / 10) = 0.753 | 1.353 |
| B | 2 | 0.50 | sqrt(5.666 / 2) = 1.683 | 2.183 |
| C | 5 | 0.40 | sqrt(5.666 / 5) = 1.065 | 1.465 |

Here `ln(17) = 2.833`, so `2 * ln(17) = 5.666`. UCB picks **arm B**, even though A has the best sample mean, because B has only been pulled twice: its true mean could easily be above A's, and finding out is cheap. Epsilon-greedy with `epsilon = 0.1` would pick A 90% of the time and explore uniformly otherwise, so over 1000 steps it spends about 100 pulls exploring, roughly 33 on each arm including the clearly weaker C, forever. UCB instead concentrates exploration on B until its bonus shrinks enough that A wins on merit.

```csharp
int ChooseUcb(double[] means, int[] pulls)
{
    int t = pulls.Sum();
    int best = 0;
    double bestScore = double.NegativeInfinity;
    for (int a = 0; a < means.Length; a++)
    {
        if (pulls[a] == 0) return a; // untried arm: infinite bonus
        double score = means[a] + Math.Sqrt(2.0 * Math.Log(t) / pulls[a]);
        if (score > bestScore) { bestScore = score; best = a; }
    }
    return best;
}

// means {0.6, 0.5, 0.4}, pulls {10, 2, 5} -> returns 1 (arm B)
```

## When to Use

- Use epsilon-greedy when simplicity matters, rewards drift over time (constant exploration adapts), or you can decay epsilon over a known horizon.
- Use UCB when rewards are stationary and you want principled, parameter-light exploration with strong regret guarantees.
- Both assume arms are independent and context-free. If the best choice depends on user features, you need a contextual bandit; if actions change future states, you need full reinforcement learning.
- Watch out for non-stationary rewards: sample means over all history react slowly, so use a constant step-size update or sliding window instead.

## Key Takeaways

- Bandits formalize explore vs exploit with no state, only arms with unknown reward means.
- Epsilon-greedy explores uniformly at random; UCB explores where uncertainty is highest via the bonus sqrt(2 ln t / n).
- In the example UCB picks arm B (UCB 2.183) over the current best mean A (1.353) because B was pulled only twice.
- UCB needs no exploration parameter, but plain versions of both strategies assume stationary rewards.
