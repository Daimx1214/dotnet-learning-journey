# Hidden Markov Models

A hidden Markov model (HMM) describes a system that moves between hidden
states with Markov transitions, where each state emits an observable symbol
with some probability. You never see the state directly, only the emissions,
yet you can still compute the probability of an observation sequence, infer
the most likely hidden path, or learn the parameters from data. HMMs power
speech recognition, part-of-speech tagging, gene finding, and activity
recognition.

## How It Works

An HMM has initial probabilities pi, a transition matrix A where A[i][j] is
the probability of moving from state i to state j, and emission probabilities
B where B[i][o] is the probability of observing symbol o in state i. The
forward algorithm computes alpha_t(i), the probability of the observations up
to time t and being in state i at time t, with the recurrence
alpha_{t+1}(j) = B[j][o_{t+1}] * sum_i alpha_t(i) A[i][j]. Summing alpha over
the final states gives the total probability of the observation sequence.
Dynamic programming makes this O(T N^2) instead of enumerating all N^T paths.

## Worked Example

Weather is hidden (Sunny or Rainy); activities are observed (Walk or Shop).
pi = (0.6, 0.4). Transitions: Sunny -> (0.7 Sunny, 0.3 Rainy),
Rainy -> (0.4 Sunny, 0.6 Rainy). Emissions: Sunny emits Walk 0.6, Shop 0.3;
Rainy emits Walk 0.1, Shop 0.4. (Remaining probability is other activities.)
Observe the sequence Walk, then Shop.

- t=1, Walk: alpha = (0.6*0.6, 0.4*0.1) = (0.36, 0.04).
- t=2, Shop, Sunny: 0.3 * (0.36*0.7 + 0.04*0.4) = 0.3 * 0.268 = 0.0804.
- t=2, Shop, Rainy: 0.4 * (0.36*0.3 + 0.04*0.6) = 0.4 * 0.132 = 0.0528.
- P(Walk, Shop) = 0.0804 + 0.0528 = 0.1332.

So this observation pair has probability 0.1332, and given it, the weather on
day 2 was Sunny with probability 0.0804 / 0.1332 ≈ 0.60.

```csharp
static double ForwardProbability(double[] pi, double[,] a, double[,] b,
                                 int[] obs) // b[state, symbol]
{
    int n = pi.Length;
    var alpha = new double[n];
    for (int i = 0; i < n; i++) alpha[i] = pi[i] * b[i, obs[0]];
    for (int t = 1; t < obs.Length; t++)
    {
        var next = new double[n];
        for (int j = 0; j < n; j++)
        {
            double sum = 0;
            for (int i = 0; i < n; i++) sum += alpha[i] * a[i, j];
            next[j] = sum * b[j, obs[t]];
        }
        alpha = next;
    }
    double total = 0;
    foreach (double v in alpha) total += v;
    return total;
}
```

## Complexity and Pitfalls

The forward algorithm costs O(T N^2) time and O(N) memory if only the total
probability is needed. Its sibling problems: Viterbi finds the single most
likely state path by replacing sums with maxes and keeping backpointers, and
Baum-Welch (an EM algorithm) learns pi, A, and B from unlabeled sequences,
converging to a local optimum. The main numerical pitfall is underflow:
alpha values shrink exponentially with T, so implementations rescale each
step or work in log space. The modeling pitfall is the Markov assumption
itself: the next state depends only on the current one, which real weather
and language only approximately satisfy.

## Key Takeaways

- An HMM pairs hidden Markov states with probabilistic emissions; only the
  emissions are observed.
- The forward algorithm sums over all paths in O(T N^2); Walk-then-Shop had
  probability 0.1332 in the example.
- Viterbi decodes the best path, Baum-Welch learns parameters via EM.
- Rescale or use log probabilities to avoid floating-point underflow.
