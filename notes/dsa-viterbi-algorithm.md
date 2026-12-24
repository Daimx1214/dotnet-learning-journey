# Viterbi Algorithm

The Viterbi algorithm finds the most likely sequence of hidden states behind
a sequence of observations in a Hidden Markov Model (HMM). Speech recognition
uses it to recover the most likely word sequence from audio, and bioinformatics
to find genes in DNA. Brute force over all state paths is exponential, but
dynamic programming does it in time linear in the sequence length: the best
path to each state at time t must extend the best path to some state at
time t-1, so only one survivor per state needs to be kept.

## How It Works

Let δₜ(s) be the probability of the best path ending in state s at time t,
having produced the observations so far. Initialize
δ₁(s) = π(s)·bₛ(o₁), where π is the initial state distribution and bₛ(o) is
the emission probability of observation o in state s. Then recurse:
δₜ(s) = bₛ(oₜ) · max over previous states s' of [δₜ₋₁(s') · a(s'→s)],
where a is the transition probability. Alongside δ, store a backpointer
ψₜ(s) recording which s' achieved the maximum. At the end, pick the state
with the largest δ and follow backpointers to recover the whole path. In
practice the recursion runs on log probabilities, turning products into sums
and avoiding floating-point underflow on long sequences.

## Worked Example

Weather is hidden (Sunny or Rainy); each day we observe an activity: walk,
shop, or clean. Initial probabilities: Sunny 0.6, Rainy 0.4. Transitions:
Sunny→Sunny 0.7, Sunny→Rainy 0.3, Rainy→Sunny 0.4, Rainy→Rainy 0.6.
Emissions: Sunny gives walk 0.6, shop 0.3, clean 0.1; Rainy gives walk 0.1,
shop 0.4, clean 0.5. Observations: walk, shop, clean.

Day 1 (walk): δ(Sunny) = 0.6·0.6 = 0.36; δ(Rainy) = 0.4·0.1 = 0.04.
Day 2 (shop): δ(Sunny) = 0.3·max(0.36·0.7, 0.04·0.4) = 0.3·0.252 = 0.0756,
from Sunny. δ(Rainy) = 0.4·max(0.36·0.3, 0.04·0.6) = 0.4·0.108 = 0.0432,
also from Sunny.
Day 3 (clean): δ(Sunny) = 0.1·max(0.0756·0.7, 0.0432·0.4) = 0.1·0.05292
= 0.005292, from Sunny. δ(Rainy) = 0.5·max(0.0756·0.3, 0.0432·0.6)
= 0.5·0.02592 = 0.01296, from Rainy.

The best final state is Rainy with path probability 0.01296 (log ≈ -4.346).
Backtracking: Rainy on day 3 came from Rainy on day 2, which came from Sunny
on day 1, so the most likely weather sequence is Sunny → Rainy → Rainy.

```csharp
// Log-space Viterbi. logTrans[i][j], logEmit[state][obs], logInit[state].
static int[] Viterbi(double[] logInit, double[][] logTrans,
                     double[][] logEmit, int[] obs)
{
    int states = logInit.Length, t = obs.Length;
    var delta = new double[states];
    var back = new int[t][];
    for (int s = 0; s < states; s++)
        delta[s] = logInit[s] + logEmit[s][obs[0]];
    for (int i = 1; i < t; i++)
    {
        back[i] = new int[states];
        var next = new double[states];
        for (int s = 0; s < states; s++)
        {
            double best = double.NegativeInfinity; int arg = 0;
            for (int p = 0; p < states; p++)
            {
                double v = delta[p] + logTrans[p][s];
                if (v > best) { best = v; arg = p; }
            }
            next[s] = best + logEmit[s][obs[i]];
            back[i][s] = arg;
        }
        delta = next;
    }
    var path = new int[t];
    path[t - 1] = Array.IndexOf(delta, delta.Max());
    for (int i = t - 1; i > 0; i--) path[i - 1] = back[i][path[i]];
    return path;
}
```

## Complexity and Pitfalls

Running time is O(T·S²) for T observations and S states, with O(T·S) memory
for backpointers. Pitfalls: multiplying many probabilities underflows to
zero, so always work in log space; zero transition or emission probabilities
become -infinity in logs, which is fine as long as at least one path stays
finite; and the single best path is not the same as the most likely state at
each position individually — that is the forward-backward algorithm's job,
and the two answers can differ.

## Key Takeaways

- Viterbi keeps, per state and time step, only the best path ending there,
  plus a backpointer to reconstruct it.
- For walk/shop/clean, the best weather path is Sunny → Rainy → Rainy with
  probability 0.01296.
- Cost is O(T·S²); use log probabilities to avoid underflow.
- Best joint path and best per-position state are different questions.
