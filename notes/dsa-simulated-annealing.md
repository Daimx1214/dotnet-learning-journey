# Simulated Annealing

Simulated annealing is a randomized local search for optimization problems where
greedy hill climbing gets stuck in local optima, such as the travelling salesman
problem (TSP) or scheduling. It sometimes accepts a worse solution on purpose,
with a probability that shrinks over time, imitating how slowly cooled metal
settles into a low-energy crystal structure.

## The Acceptance Rule

Start from some solution and repeatedly propose a small neighbour change. If the
neighbour is better or equal, always accept it. If it is worse by
`delta = newCost - currentCost` (delta > 0 for minimization), accept it with
probability:

```text
p = exp(-delta / T)
```

where `T` is the current temperature. Draw a uniform random number in [0, 1) and
accept the worse move when the draw is below `p`. Large `T` makes `p` close to
1, so the search wanders freely; small `T` makes `p` near 0, so it behaves like
greedy descent.

```csharp
double AcceptanceProbability(double delta, double temperature)
    => delta <= 0 ? 1.0 : Math.Exp(-delta / temperature);

bool Accept(double delta, double temperature, Random rng)
    => rng.NextDouble() < AcceptanceProbability(delta, temperature);
```

## Worked Example: A Worse TSP Tour

Suppose the current tour costs 120 and swapping two cities gives a tour costing
125, so delta = 5. The acceptance probability depends only on `T`:

| Temperature T | exp(-5 / T) | Meaning |
|---------------|-------------|---------|
| 10            | 0.6065      | accepted about 61% of the time |
| 5             | 0.3679      | accepted about 37% of the time |
| 2             | 0.0821      | accepted about 8% of the time |
| 1             | 0.0067      | accepted under 1% of the time |

For example exp(-5/10) = exp(-0.5) = 0.6065, and exp(-5/5) = exp(-1) = 0.3679.
The same delta is easy to accept early and almost impossible late, which is
exactly the explore-then-settle behaviour we want. Note the scale matters: if
tour costs were in thousands, a delta of 5 would be tiny and `T` would need to
start proportionally larger.

## Cooling Schedules

Temperature must fall gradually. The common geometric schedule multiplies `T` by
a factor alpha slightly below 1 after each step or each batch of steps:

```csharp
double temperature = 100.0;
for (int step = 0; step < 100_000 && temperature > 0.01; step++)
{
    // propose a neighbour, accept or reject using temperature
    temperature *= 0.9995;
}
```

With alpha = 0.95 applied per stage, `T` goes 100, then 100 x 0.95^10 = 59.87
after 10 stages, 35.85 after 20, 7.69 after 50, and 0.59 after 100 stages.
Cooling too fast freezes the search in a poor local optimum; cooling too slowly
wastes time wandering. A practical approach is to tune the start temperature so
early worse moves are accepted often (around 80% for typical deltas) and the end
temperature so they almost never are.

## Neighbourhood Moves

The neighbour function is problem-specific and must be able to reach good
solutions in small steps. For TSP, swapping two cities or reversing a segment
(2-opt) are standard. For scheduling, moving one job to another slot works.
Small moves keep delta small, which keeps the acceptance rule meaningful; huge
random restarts at every step turn the method into random sampling.

## Keeping the Best Solution

The current solution at the end is usually good, but because worse moves are
accepted along the way, track the best solution ever seen separately and return
that. Also consider reheating: if no improvement happens for a long stretch,
raise `T` again briefly to escape a deep local optimum.

## Common Pitfalls

- Using a temperature scale unrelated to typical delta values, so worse moves
  are either always or never accepted.
- Cooling in too few steps; annealing needs many iterations to earn its keep
  over plain hill climbing with random restarts.
- Forgetting that delta's sign convention flips for maximization problems;
  define delta as "how much worse" so the formula stays the same.
- Expecting a guaranteed optimum: annealing is a heuristic, and results vary
  between runs, so seed the random generator when reproducibility matters.

## Key Takeaways

- Accept worse moves with probability exp(-delta / T) to escape local optima.
- High temperature explores, low temperature exploits; cool gradually, e.g. geometrically.
- Temperature must be scaled to the problem's typical cost differences.
- Neighbour moves should be small and able to reach good solutions step by step.
- Track the best solution seen, because the final current solution may be worse.
