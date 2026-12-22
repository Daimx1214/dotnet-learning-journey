# Minimax with Alpha-Beta Pruning: Searching Game Trees

Minimax is how a program plays a two-player, zero-sum game with perfect information — chess,
checkers, tic-tac-toe. It builds a tree of possible moves: at my nodes I pick the move with the
highest score, at the opponent's nodes they pick the move with the lowest score (best for them,
worst for me), and leaf positions are scored by an evaluation function. Alpha-beta pruning is an
optimisation that skips branches which cannot change the final decision, giving exactly the same
move as plain minimax while visiting far fewer nodes.

## How it works

Two bounds travel down the tree:

- **Alpha**: the best score the maximising player can already guarantee.
- **Beta**: the best score the minimising player can already guarantee.

At a maximising node, alpha rises as better children are found. At a minimising node, beta falls.
The moment alpha >= beta, the current branch is pointless: the opponent (or I) already has a
better alternative elsewhere, so the rest of this branch can be pruned without looking at it. The
pruning is safe — the pruned values could not have influenced any ancestor's choice.

How much pruning happens depends on move ordering. If the best moves are examined first, bounds
tighten early and huge subtrees are cut: with perfect ordering, the nodes visited drop from O(b^d)
to about O(b^(d/2)), effectively doubling the search depth for the same effort. With worst-case
ordering, nothing is pruned.

## Worked example

Leaves, left to right: `3, 5, 6, 9, 1, 2, 0, -1`. The root is a maximising node, its two children
are minimising, and their children are maximising nodes over pairs of leaves.

```text
              MAX
            /     \
         MIN       MIN
        /   \     /   \
     MAX   MAX MAX   MAX
     3 5   6 9 1 2   0 -1
```

Plain minimax: the left MIN sees max(3, 5) = 5 and max(6, 9) = 9, so it returns min(5, 9) = 5. The
right MIN sees max(1, 2) = 2 and max(0, -1) = 0, so it returns min(2, 0) = 0. The root takes
max(5, 0) = **5** and plays the left move.

With alpha-beta, left to right: the left subtree evaluates as above and the root sets alpha = 5,
meaning the maximiser already guarantees 5. In the right subtree, the first MAX returns max(1, 2)
= 2, so that MIN node's beta falls to 2. Now alpha (5) >= beta (2): whatever the second MAX pair
`(0, -1)` holds, this MIN node will return at most 2, which the root will never prefer over 5. The
pair is pruned unread. Only 6 of the 8 leaves are visited, and the answer is still 5.

## C# sketch

```csharp
static int AlphaBeta(Node node, int depth, int alpha, int beta, bool maximising)
{
    if (depth == 0 || node.IsTerminal) return Evaluate(node);
    if (maximising)
    {
        int best = int.MinValue;
        foreach (var child in node.Children)
        {
            best = Math.Max(best,
                AlphaBeta(child, depth - 1, alpha, beta, false));
            alpha = Math.Max(alpha, best);
            if (alpha >= beta) break; // beta cut-off: prune the rest
        }
        return best;
    }
    else
    {
        int best = int.MaxValue;
        foreach (var child in node.Children)
        {
            best = Math.Min(best,
                AlphaBeta(child, depth - 1, alpha, beta, true));
            beta = Math.Min(beta, best);
            if (alpha >= beta) break; // alpha cut-off: prune the rest
        }
        return best;
    }
}
```

The root tries each legal move this way (alpha = -inf, beta = +inf) and plays the best.

## Complexity, uses, and pitfalls

Plain minimax visits O(b^d) nodes for branching factor b and depth d — in chess b is about 35, so
even depth 6 is over a billion positions. Alpha-beta with good move ordering (captures first,
killer moves, transposition tables) cuts this to roughly O(b^(d/2)), which is why real engines
search 20+ plies. The evaluation function matters as much as depth: it estimates who is winning
from material, position, and mobility when the search stops.

Pitfalls to watch:

- The horizon effect: a loss just beyond the search depth looks fine. Extensions
  and quiescence search (searching captures until the position is quiet) help.
- Move ordering is not optional decoration; poor ordering can erase all pruning.
- Alpha-beta assumes an optimal opponent and a zero-sum score. It does not fit
  games with hidden information or chance (cards, dice) without modification.
- Returning the bound instead of the exact value on a cut-off (fail-soft vs fail-hard)
  must be handled consistently, especially with transposition tables.

## Key Takeaways

- Minimax alternates maximising and minimising layers over a game tree.
- Alpha and beta track what each player already guarantees; alpha >= beta means
  prune.
- Pruning never changes the chosen move, only the effort to find it.
- Good move ordering roughly square-roots the search, doubling reachable depth.
