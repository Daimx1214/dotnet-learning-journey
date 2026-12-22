# Monte Carlo Tree Search: Learning Which Moves to Explore

Monte Carlo tree search (MCTS) plays games where the branching factor is too large for minimax —
Go has around 250 legal moves per turn, so even a shallow full-width search is hopeless. Instead
of evaluating every move, MCTS builds a tree gradually, spending its time on the lines that look
promising. It powered AlphaGo's move selection and is now used in planning, scheduling, and other
sequential decision problems where a simulator exists.

## How it works

Each iteration has four phases:

1. **Selection**: starting at the root, repeatedly pick the child with the best
   UCB1 score (below) until reaching a node that is not fully expanded.
2. **Expansion**: add one new child node for an untried move. 3. **Simulation (rollout)**: play
the game out from there to the end, using a
   fast policy — random moves, or a neural network's suggestions — and record
   who won.
4. **Backpropagation**: walk back up the path, incrementing visit counts and
   adding the result to each node's win total.

The UCB1 score balances exploiting moves that have won often against exploring moves tried rarely:

```text
UCB1 = (wins / visits) + c * sqrt( ln(parentVisits) / visits )
```

The first term is the observed win rate. The second is an exploration bonus that shrinks as a
child is visited more and grows slowly as its siblings are visited. The constant c (often sqrt(2))
tunes how curious the search is. After the time budget runs out, the move played is usually the
root child with the most visits, which is more robust than the highest win rate.

## Worked example

A node has been visited 100 times, so ln(100) ≈ 4.605. Its three children, with c = sqrt(2) ≈
1.414:

- A: 30 wins in 50 visits. Win rate 0.60.
  UCB1 = 0.60 + 1.414 * sqrt(4.605 / 50) ≈ 0.60 + 0.429 = **1.029**.
- B: 14 wins in 20 visits. Win rate 0.70.
  UCB1 = 0.70 + 1.414 * sqrt(4.605 / 20) ≈ 0.70 + 0.679 = **1.379**.
- C: 24 wins in 30 visits. Win rate 0.80.
  UCB1 = 0.80 + 1.414 * sqrt(4.605 / 30) ≈ 0.80 + 0.554 = **1.354**.

Selection picks **B**, not C, even though C has the best win rate. B has been tried only 20 times,
so its true strength is less certain and its exploration bonus is larger. Suppose the rollout from
B is a win: backpropagation makes B 15 wins in 21 visits and the parent 101 visits, and the next
selection recomputes all three scores with the updated numbers. Over thousands of iterations the
visit counts concentrate on the genuinely strong moves while still checking the rest.

## C# sketch

```csharp
class Node
{
    public Node Parent;
    public List<Node> Children = new();
    public int Visits;
    public double Wins; // from the perspective of the player who moved here

    public double Ucb1(double c = 1.414)
    {
        if (Visits == 0) return double.PositiveInfinity; // try untried first
        double exploit = Wins / Visits;
        double explore = c * Math.Sqrt(Math.Log(Parent.Visits) / Visits);
        return exploit + explore;
    }

    public Node BestChild() => Children.MaxBy(n => n.Ucb1());
}

static void Backpropagate(Node node, double result)
{
    for (var n = node; n != null; n = n.Parent)
    {
        n.Visits++;
        n.Wins += result;
        result = 1.0 - result; // flip perspective each level up
    }
}
```

The perspective flip is the detail everyone gets wrong once: each level stores wins from its own
mover's point of view, so the result flips at every step up.

## Complexity, uses, and pitfalls

MCTS has no fixed complexity bound like O(b^d); it is an anytime algorithm that improves with more
iterations and can stop whenever the clock says so. Memory grows by one node per iteration. Its
strength comes from focusing effort: it searches deep along plausible lines and barely touches bad
ones, which suits huge branching factors where alpha-beta pruning cannot help. Beyond board games
it appears in general game playing, robotics planning, and program synthesis.

Pitfalls to watch:

- Rollout quality: purely random playouts are noisy in tactical games. Light
  heuristics or a learned policy/value network (the AlphaGo approach) help a lot.
- The exploration constant c needs tuning per game; too high wastes time on bad moves,
  too low locks onto the first decent move found.
- Unvisited children must be tried before UCB1 comparisons make sense, hence the
  infinity score above.
- Wins must be recorded from a consistent perspective, or the tree learns to
  prefer losing moves.

## Key Takeaways

- MCTS grows a tree by selection, expansion, simulation, and backpropagation.
- UCB1 balances win rate against an exploration bonus for rarely tried moves.
- It is an anytime algorithm: more iterations, better move, stop when time is up.
- It shines where branching factors crush minimax, as in Go.
