# 2-SAT

**2-SAT** is the satisfiability problem where every clause has exactly
two literals: `(x ∨ y)`, `(¬x ∨ z)`, and so on. Unlike general SAT,
which is NP-complete, 2-SAT is solvable in linear time — by turning
the clauses into a graph and looking for strongly connected components.

## From Clauses to an Implication Graph

A clause `(a ∨ b)` is logically equivalent to two implications:

```text
(a ∨ b)  ≡  (¬a → b)  ∧  (¬b → a)
```

"If a is false, b must be true" and vice versa. Build a graph with one
node per literal (`x` and `¬x` for each variable) and add both directed
edges for every clause. A satisfying assignment must respect every
edge: if it makes `¬a` true, it must also make `b` true.

```csharp
// Literals: variable i uses nodes 2*i (x_i) and 2*i+1 (¬x_i).
// Negation flips the last bit: Neg(l) = l ^ 1.
void AddClause(List<int>[] graph, List<int>[] reverse, int a, int b)
{
    graph[a ^ 1].Add(b);  reverse[b].Add(a ^ 1); // ¬a → b
    graph[b ^ 1].Add(a);  reverse[a].Add(b ^ 1); // ¬b → a
}
```

The graph has `2n` nodes and `2m` edges for n variables and m clauses.

## SCCs Decide Satisfiability

The key theorem: the formula is **unsatisfiable if and only if some
variable `x` and its negation `¬x` lie in the same strongly connected
component (SCC)**. If `x` and `¬x` reach each other, the implications
force `x → ¬x` and `¬x → x` — a contradiction no assignment can satisfy.

If no variable shares an SCC with its negation, the formula is
satisfiable, and the assignment falls out of the SCC order. Compute
SCCs with Kosaraju's or Tarjan's algorithm in O(n + m), then assign:

```text
x is TRUE  iff  comp[x] > comp[¬x]     (Kosaraju component numbering)
```

Kosaraju numbers components in reverse topological order of the
condensation graph: a component discovered later cannot reach an
earlier one. Setting `x` true when its component comes later is safe,
because any implication `x → y` then forces `y`'s component to be at
least as late, so `y` is true too. (With Tarjan's numbering the
comparison flips: `x` is true iff `comp[x] < comp[¬x]`.)

```csharp
// Kosaraju: first pass order on graph, second pass on reverse graph.
bool[]? Solve2Sat(int n, List<(int a, int b)> clauses)
{
    int N = 2 * n;
    var graph = new List<int>[N];
    var reverse = new List<int>[N];
    for (int i = 0; i < N; i++) { graph[i] = new(); reverse[i] = new(); }
    foreach (var (a, b) in clauses) AddClause(graph, reverse, a, b);

    // ... Kosaraju to fill comp[0..N-1] ...

    var assignment = new bool[n];
    for (int i = 0; i < n; i++)
    {
        if (comp[2 * i] == comp[2 * i + 1]) return null; // unsatisfiable
        assignment[i] = comp[2 * i] > comp[2 * i + 1];
    }
    return assignment;
}
```

## Worked Example: Three Variables

Variables `x1, x2, x3` with clauses:

```text
(x1 ∨ x2), (¬x1 ∨ x3), (¬x2 ∨ ¬x3), (¬x1 ∨ ¬x2), (x2 ∨ ¬x3)
```

The ten implications:

| Clause | Implications |
|--------|--------------|
| (x1 ∨ x2) | ¬x1 → x2, ¬x2 → x1 |
| (¬x1 ∨ x3) | x1 → x3, ¬x3 → ¬x1 |
| (¬x2 ∨ ¬x3) | x2 → ¬x3, x3 → ¬x2 |
| (¬x1 ∨ ¬x2) | x1 → ¬x2, x2 → ¬x1 |
| (x2 ∨ ¬x3) | ¬x2 → ¬x3, x3 → x2 |

Strongly connected components (computed by Kosaraju):

- **SCC 0:** {x1, ¬x2, x3} — cycle x1 → x3 → ¬x2 → x1.
- **SCC 1:** {¬x1, x2, ¬x3} — cycle ¬x1 → x2 → ¬x3 → ¬x1.

No variable shares an SCC with its negation, so the formula is
satisfiable. One condensation edge runs SCC 0 → SCC 1 (via
¬x2 → ¬x3). Assignment rule `comp[x] > comp[¬x]`:

- x1: comp 0 vs ¬x1 comp 1 → 0 > 1 is false → **x1 = false**.
- x2: comp 1 vs ¬x2 comp 0 → 1 > 0 is true → **x2 = true**.
- x3: comp 0 vs ¬x3 comp 1 → 0 > 1 is false → **x3 = false**.

Check the assignment `(false, true, false)` against all five clauses:

| Clause | Evaluates to |
|--------|--------------|
| (x1 ∨ x2) = (F ∨ T) | true |
| (¬x1 ∨ x3) = (T ∨ F) | true |
| (¬x2 ∨ ¬x3) = (F ∨ T) | true |
| (¬x1 ∨ ¬x2) = (T ∨ F) | true |
| (x2 ∨ ¬x3) = (T ∨ T) | true |

All five hold. Brute force over the 8 assignments confirms this is the
**unique** satisfying assignment.

## When 2-SAT Shows Up

2-SAT appears whenever a problem reduces to binary choices with
pairwise constraints:

- **Placement with conflicts:** put each item on side A or side B;
  "these two cannot both be on A" is `(¬x ∨ ¬y)`.
- **Scheduling with two slots:** each job goes in slot 1 or 2; a clash
  between two jobs in the same slot is a 2-CNF clause.
- **Graph bipartition with extra rules:** 2-colouring is itself a set
  of `(x ∨ y) ∧ (¬x ∨ ¬y)` clauses (endpoints must differ).
- **Circuit/layout problems:** each component has two orientations;
  conflicts between orientations are binary clauses.

If a clause ever needs three literals, the problem is 3-SAT and the
linear-time trick is gone — that boundary is exactly what makes 2-SAT
worth recognising.

## Complexity and Limits

- Time O(n + m), memory O(n + m): one graph, two DFS passes.
- Only 2-CNF works. A single 3-literal clause makes the problem
  NP-complete, so check the clause size before reaching for this.
- The SCC test is exact: if `x` and `¬x` share a component, no
  assignment exists — there is nothing to search for.

## Key Takeaways

- A clause `(a ∨ b)` becomes two implications, `¬a → b` and
  `¬b → a`; the whole formula becomes a graph with `2n` nodes.
- The formula is unsatisfiable exactly when some variable shares a
  strongly connected component with its negation.
- With Kosaraju numbering, `x` is true iff `comp[x] > comp[¬x]`
  (the comparison flips with Tarjan's numbering).
- The worked example has SCCs {x1, ¬x2, x3} and {¬x1, x2, ¬x3},
  giving the unique solution **x1 = false, x2 = true, x3 = false**,
  verified against all five clauses and by brute force.
- 2-SAT runs in linear time O(n + m); it applies to binary choices
  with pairwise constraints (placement, two-slot scheduling, extra
  rules on bipartition).
- One 3-literal clause breaks it: that is 3-SAT, which is NP-complete.
