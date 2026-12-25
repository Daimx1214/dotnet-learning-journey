# Markov Chains

A Markov chain models a system that hops between states where the next state
depends only on the current one, not on the full history. This "memoryless"
property is called the Markov property, and it is a surprisingly good
approximation for weather, board games, web surfing, queue lengths, and word
sequences in text generation. All the behaviour is captured by a transition
matrix P, where P[i][j] is the probability of moving from state i to state j,
and each row sums to 1.

## How It Works

A distribution over states is a row vector v whose entries sum to 1. One step
of the chain is the matrix product v' = vP, and t steps are vP^t, so long-run
behaviour comes from repeatedly multiplying. If the chain is irreducible
(every state reachable from every other) and aperiodic (no fixed cycle length),
it has a unique stationary distribution π satisfying π = πP: start there and
the distribution never changes, and starting anywhere else the distribution
converges to π. The stationary values also equal the long-run fraction of
time spent in each state. PageRank is precisely the stationary distribution of
a chain built from web links plus teleportation.

## Worked Example

Model weather with states Sunny and Rainy and transition matrix
P = [[0.8, 0.2], [0.4, 0.6]]: a sunny day stays sunny with probability 0.8,
while a rainy day clears up with probability 0.4. Starting from a certainly
sunny day, v = [1, 0]. After one day v = [0.8, 0.2]. After two days:
sunny = 0.8·0.8 + 0.2·0.4 = 0.72, rainy = 0.28. After three days
[0.688, 0.312], after four [0.675, 0.325]. The values creep toward the
stationary distribution: solving π = πP with π_s + π_r = 1 gives
0.2·π_s = 0.4·π_r, so π_s = 2/3 ≈ 0.667 and π_r = 1/3 ≈ 0.333. In the long
run two thirds of days are sunny, no matter what today looks like; today's
weather only affects the next few days.

```csharp
// Advance a state distribution by the given number of steps.
static double[] Step(double[] v, double[,] p, int steps)
{
    int n = v.Length;
    for (int s = 0; s < steps; s++)
    {
        var next = new double[n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                next[j] += v[i] * p[i, j];
        v = next;
    }
    return v;
}
// P = {{0.8, 0.2}, {0.4, 0.6}}, Step([1, 0], P, 2) == [0.72, 0.28]
```

## Complexity and Pitfalls

One step costs O(n²) for n states, or O(E) with a sparse matrix holding only
the E allowed transitions; raising P to a large power by repeated squaring
costs O(n³ log t) but is rarely needed since iteration converges. Pitfalls:
the memoryless assumption is an approximation, so check whether history really
is irrelevant (yesterday's weather does carry extra signal). Periodic chains
never settle, they oscillate; reducible chains have several stationary
distributions depending on the starting component. And estimated transition
probabilities from little data are noisy, especially for rare states.

## Key Takeaways

- A Markov chain's next state depends only on the current state; the
  transition matrix rows each sum to 1.
- Distributions evolve by v' = vP; the weather example goes
  [1, 0] → [0.8, 0.2] → [0.72, 0.28] toward [2/3, 1/3].
- Irreducible, aperiodic chains have a unique stationary distribution equal
  to the long-run time fraction in each state.
- PageRank, random walks, and simple text generators are all Markov chains
  in disguise.
