# NP-Completeness Basics

Some problems have no known fast solution, and NP-completeness
is the formal statement of that situation. It does not say a
problem is unsolvable — it says the problem is *as hard as* every
other problem in NP, so a fast algorithm for it would give a
fast algorithm for all of them.

## P vs NP

- **P** — problems solvable in polynomial time: sorting,
  shortest path, matching. We have efficient algorithms.
- **NP** — problems whose *solutions* can be verified in
  polynomial time. Given a claimed answer, checking it is fast,
  even if finding it is slow. Sudoku: verifying a filled grid
  takes O(n²); finding the fill is the hard part.
- **P ⊆ NP**, because solving a problem is at least as hard as
  verifying a solution. The open question is whether P = NP.
  Most computer scientists believe P ≠ NP, but nobody has proved
  it — it is a million-dollar Clay Millennium Prize problem.

## Reductions: The Direction Matters

A **reduction** from problem A to problem B means: if you can
solve B efficiently, you can solve A efficiently (by translating
A's instances into B's). To prove B is hard, reduce a *known
hard* problem **to** B — never the other way round. Reducing B to
a known hard problem proves nothing about B; reducing a known
hard problem to B shows B is at least as hard as the known one.

```
A ≤p B  means:  A reduces to B in polynomial time.
If B ∈ P, then A ∈ P.   (contrapositive: if A ∉ P, then B ∉ P)
```

## NP-Complete Problems

A problem is **NP-complete** if it is in NP *and* every problem
in NP reduces to it. The first was **3-SAT** (Cook-Levin,
1971): deciding whether a boolean formula in conjunctive normal
form with 3 literals per clause is satisfiable. From 3-SAT,
reductions fan out to thousands of others:

- **Vertex Cover** — is there a set of k vertices touching every
  edge? (Scheduling, network monitoring.)
- **Clique** — does the graph contain a complete subgraph of
  size k? (Community detection, bioinformatics.)
- **Hamiltonian Path** — is there a path visiting every vertex
  exactly once? (Routing, the travelling salesperson's cousin.)
- **Subset Sum, Knapsack, Graph Colouring, Travelling
  Salesperson** — all NP-complete in their decision forms.

## What NP-Completeness Does and Does Not Imply

**It does imply:**

- No known polynomial-time algorithm exists, and finding one
  for any NP-complete problem would prove P = NP.
- You should stop hunting for a perfect efficient algorithm and
  change the goal: approximation, heuristics, or exponential
  algorithms that are fast on small inputs.

**It does not imply:**

- The problem is unsolvable. Brute force always works — it is
  just slow (exponential in the input size).
- Real instances are hopeless. SAT solvers routinely solve
  industrial 3-SAT instances with millions of variables; the
  hardness is worst-case, not typical-case.
- Approximations are impossible. Vertex Cover has a simple
  2-approximation; TSP with the triangle inequality has a
  1.5-approximation (Christofides).
- Small inputs are hard: an O(2^n) algorithm is fine for n = 25.

## Key Takeaways

- P = efficiently solvable; NP = efficiently verifiable; P ⊆ NP,
  and whether P = NP is unproven.
- To prove B hard, reduce a known hard problem *to* B; the
  direction of the reduction is the whole proof.
- 3-SAT was the first NP-complete problem (Cook-Levin); Vertex
  Cover, Clique, Hamiltonian Path and TSP follow by reduction.
- NP-complete means "as hard as all of NP", not "unsolvable" —
  brute force works, SAT solvers handle huge real instances, and
  approximation algorithms exist.
- In practice, NP-completeness is a signal to change strategy:
  approximate, use heuristics, or exploit small inputs.
