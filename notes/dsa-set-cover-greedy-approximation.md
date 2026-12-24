# Set Cover Greedy Approximation

Set cover asks for the cheapest collection of sets whose union is a given
universe of elements: placing guards to watch rooms, choosing tests to cover
faults, or picking facilities to serve cities. It is NP-hard and famously
hard to approximate, yet the obvious greedy rule, repeatedly buy the set with
the lowest cost per newly covered element, guarantees a solution within a
factor H_n = 1 + 1/2 + ... + 1/n (about ln n) of optimal. That logarithmic
factor is essentially the best any polynomial algorithm can do.

## How It Works

Maintain the set of uncovered elements. At each step, for every candidate set
compute cost / (number of its elements still uncovered), pick the minimum,
add it to the cover, and remove its elements from the uncovered pool. Repeat
until nothing is uncovered. The analysis charges each element the price paid
per element when it was first covered; comparing against the optimal cover
shows the total charge is at most H_n times the optimal cost. Intuition: if
k elements remain, some optimal set covers its share of them at average cost
at most OPT/k per element, and greedy never pays more per element than that
best available rate.

## Worked Example

Universe {1,2,3,4,5,6} with sets A = {1,2,3} cost 2, B = {4,5,6} cost 2,
C = {1,2,3,4,5,6} cost 5, D = {3,4} cost 1.5.

- Initial cost per element: A = 2/3 ≈ 0.67, B = 2/3 ≈ 0.67, C = 5/6 ≈ 0.83,
  D = 1.5/2 = 0.75. Greedy picks A (tie with B, either order works),
  covering {1,2,3} for 2.
- Remaining {4,5,6}: B costs 2/3 ≈ 0.67 per element, C costs 5/3 ≈ 1.67,
  D costs 1.5/1 = 1.5 (only element 4 is new). Greedy picks B for 2.

Total cost 4, which here equals the optimum (A + B). The guarantee allows up
to H_6 = 2.45 times optimal, i.e. up to 9.8 on this instance, so greedy did
far better than its worst case. Note greedy correctly rejected C, the single
set covering everything, because its per-element price was worse.

```csharp
static List<int> GreedySetCover(HashSet<int> universe,
                                List<HashSet<int>> sets, double[] costs)
{
    var uncovered = new HashSet<int>(universe);
    var chosen = new List<int>();
    while (uncovered.Count > 0)
    {
        int best = -1; double bestRatio = double.MaxValue;
        for (int i = 0; i < sets.Count; i++)
        {
            int fresh = sets[i].Count(uncovered.Contains);
            if (fresh == 0) continue;
            double ratio = costs[i] / fresh;
            if (ratio < bestRatio) { bestRatio = ratio; best = i; }
        }
        if (best < 0) throw new InvalidOperationException("No cover exists.");
        chosen.Add(best);
        uncovered.ExceptWith(sets[best]);
    }
    return chosen;
}
```

## Complexity and Pitfalls

The naive implementation rescans all sets each round: O(min(n, m) * total set
size) for m sets, fine for moderate inputs; lazy priority queues speed up
large instances. The H_n bound is tight for greedy on constructed instances,
and no polynomial algorithm achieves (1 - epsilon) ln n unless P = NP, so do
not hunt for a constant-factor method. A common bug is ranking by cost per
element of the whole set instead of per newly covered element, which breaks
the guarantee. Also verify feasibility first: if some element is in no set,
greedy loops forever unless the no-progress case is detected, as in the code
above. For unweighted set cover the same rule (pick the set covering the most
new elements) gives the same H_n guarantee.

## Key Takeaways

- Greedy buys the cheapest cost per newly covered element, recomputed each
  round.
- The guarantee is H_n ≈ ln n times optimal, and that is essentially optimal
  for polynomial algorithms.
- In the example greedy found the optimum cost 4 (A + B) against an allowed
  worst case of 2.45 x 4 = 9.8.
- Rank by fresh elements only, and detect infeasible instances explicitly.
