# Genetic Algorithms

A genetic algorithm (GA) searches for good solutions by evolving a population of
candidate solutions over generations. Each candidate is encoded as a chromosome,
scored by a fitness function, and fitter candidates are more likely to be chosen
as parents. Children are produced by crossover (mixing two parents) and mutation
(small random changes), imitating natural selection.

## Encoding and Fitness

The encoding must make crossover and mutation meaningful. For a knapsack problem
with four items, a chromosome is a 4-bit string where bit 1 means "take the
item". Fitness is the total value when the weight fits the capacity, and 0 (or a
penalty) when it does not, so infeasible solutions die out.

```csharp
// Items: (weight, value) A(3,4) B(4,5) C(5,6) D(2,3), capacity 10
int Fitness(bool[] take)
{
    int weight = 0, value = 0;
    int[] w = { 3, 4, 5, 2 }, v = { 4, 5, 6, 3 };
    for (int i = 0; i < 4; i++)
        if (take[i]) { weight += w[i]; value += v[i]; }
    return weight <= 10 ? value : 0;
}
```

## Worked Example: One Generation

Start with four chromosomes and score them:

| Chromosome | Items taken | Weight | Value | Fitness |
|------------|-------------|--------|-------|---------|
| 1011 | A, C, D | 3+5+2 = 10 | 4+6+3 = 13 | 13 |
| 1101 | A, B, D | 3+4+2 = 9  | 4+5+3 = 12 | 12 |
| 0110 | B, C    | 4+5 = 9    | 5+6 = 11   | 11 |
| 1111 | A, B, C, D | 3+4+5+2 = 14 | over capacity | 0 |

Total fitness is 13 + 12 + 11 + 0 = 36. With roulette-wheel selection, each
parent slot picks 1011 with probability 13/36 = 0.3611, 1101 with 12/36 =
0.3333, 0110 with 11/36 = 0.3056, and 1111 never. Fitter chromosomes get more
children on average, but weaker ones still contribute genetic material.

## Crossover and Mutation

Single-point crossover picks a cut point and swaps tails. Crossing 1011 and 0110
after position 2 gives children 10|10 = 1010 and 01|11 = 0111. Child 1010 takes
A and C: weight 3+5 = 8, value 4+6 = 10, fitness 10. Child 0111 takes B, C, D:
weight 4+5+2 = 11, over capacity, fitness 0. Crossover can therefore produce
worse children; selection in the next generation filters them out.

Mutation flips each bit with a small probability, often around 1/chromosome
length. Flipping the third bit of 1010 gives 1000 (only A, fitness 4), while
flipping the fourth bit gives 1011, the best solution with fitness 13. Mutation
is what reintroduces bits that selection may have eliminated from the whole
population.

```csharp
bool[] Crossover(bool[] a, bool[] b, int cut)
{
    var child = new bool[a.Length];
    for (int i = 0; i < a.Length; i++)
        child[i] = i < cut ? a[i] : b[i];
    return child;
}

void Mutate(bool[] chromosome, double rate, Random rng)
{
    for (int i = 0; i < chromosome.Length; i++)
        if (rng.NextDouble() < rate) chromosome[i] = !chromosome[i];
}
```

## Elitism and Termination

Copying the best one or two chromosomes unchanged into the next generation
(elitism) guarantees the best fitness never goes backwards. Run for a fixed
number of generations, a time budget, or until the best fitness stops improving
for many generations. Keep the best-ever chromosome separately, like in
simulated annealing.

## Common Pitfalls

- A fitness function that does not reward partial progress leaves selection with
  nothing to climb; shape it so near-misses score better than far ones.
- Mutation rate too high destroys good chromosomes; too low lets the population
  converge prematurely to one mediocre solution.
- Population too small loses diversity quickly, while too large wastes
  evaluations; a few dozen to a few hundred is a common starting range.
- Encoding constraints only through fitness 0 can waste most evaluations when
  feasible solutions are rare; repair operators or penalty terms help there.

## Key Takeaways

- Encode solutions as chromosomes and score them with a fitness function.
- Selection favours fitter parents proportionally, e.g. 13/36 vs 11/36 above.
- Crossover mixes parents, mutation restores lost diversity; both can hurt.
- Elitism preserves the best solution across generations.
- GAs are heuristics: tune population, rates, and fitness shape per problem.
