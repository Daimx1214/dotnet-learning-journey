# Grundy Numbers and the Sprague-Grundy Theorem

A **Grundy number** (or nim-value) turns any impartial game — a
game where both players have the same moves from any position —
into a pile of Nim. The Grundy number of a position is the
**mex** (minimum excluded value) of the Grundy numbers of all
positions reachable in one move:

```
g(position) = mex { g(next) : next is a legal move }
```

`mex` of a set is the smallest non-negative integer not in the
set: `mex{0, 1, 3} = 2`, `mex{1, 2} = 0`, `mex{} = 0`. A position
with Grundy number 0 is losing for the player to move; any
non-zero Grundy number is winning.

## Sprague-Grundy: Games Add Up Like Nim Heaps

The theorem: a game that splits into independent sub-games is
equivalent to a Nim heap whose size is the **xor** of the
sub-games' Grundy numbers. So a position is losing exactly when
the xor of its components' Grundy numbers is 0 — the same rule
as Nim, where a position with heap sizes `h1, h2, ..., hk` is
losing exactly when `h1 ^ h2 ^ ... ^ hk = 0`.

```csharp
// Grundy numbers for the take-away game: remove 1, 2 or 3 stones.
static int[] TakeAwayGrundy(int n)
{
    var g = new int[n + 1];
    for (int i = 1; i <= n; i++)
    {
        var seen = new HashSet<int>();
        for (int take = 1; take <= 3 && take <= i; take++)
            seen.Add(g[i - take]);
        int mex = 0;
        while (seen.Contains(mex)) mex++;
        g[i] = mex;
    }
    return g;
}

// Nim: first player wins iff xor of heap sizes != 0.
static bool FirstPlayerWinsNim(int[] heaps)
{
    int xor = 0;
    foreach (int h in heaps) xor ^= h;
    return xor != 0;
}
```

## Worked Example: Nim Heaps [3, 4, 5]

`3 ^ 4 ^ 5`: `3 ^ 4 = 7` (011 ^ 100 = 111), then `7 ^ 5 = 2`
(111 ^ 101 = 010). The xor is **2**, not 0, so the **first player
wins**. The winning move reduces one heap so the xor becomes 0:
change heap 3 to 1, since `1 ^ 4 ^ 5 = 0` (001 ^ 100 ^ 101 =
000). After that move the opponent faces a zero-xor position and
loses with perfect play.

## Worked Example: Take-Away Game (Remove 1, 2 or 3 Stones)

Grundy numbers by hand, `g(n) = mex{g(n-1), g(n-2), g(n-3)}`:

| n | reachable Grundy values | g(n) |
| --- | --- | --- |
| 0 | (none) | 0 |
| 1 | {g(0)} = {0} | 1 |
| 2 | {g(1), g(0)} = {1, 0} | 2 |
| 3 | {g(2), g(1), g(0)} = {2, 1, 0} | 3 |
| 4 | {g(3), g(2), g(1)} = {3, 2, 1} | 0 |
| 5 | {g(4), g(3), g(2)} = {0, 3, 2} | 1 |
| 6 | {g(5), g(4), g(3)} = {1, 0, 3} | 2 |

The pattern repeats with period 4: `0, 1, 2, 3, 0, 1, 2, 3, ...`.
Positions with `n % 4 == 0` are losing (Grundy 0); all others are
winning. So a pile of 7 stones (`g(7) = 3`) is winning, and the
winning move removes 3 stones to leave 4 (`g(4) = 0`).

## When to Use It

- Any impartial game that decomposes into independent piles or
  components: Nim variants, turning-turtles, splitting a heap
  into two smaller heaps, Dawson's Kayles.
- Competitive programming problems that ask "who wins?" for a
  game with a small state space — compute Grundy numbers with DP
  and xor them.
- Analysing a game once, then answering many queries fast, since
  the periodic pattern (like the period-4 above) often lets you
  answer in O(1).

## Trade-Offs

- Sprague-Grundy only applies to **impartial** games (same moves
  for both players) with no draws and no hidden information.
  Partizan games (chess, where the players move different pieces)
  need different theory.
- Computing Grundy numbers by DP can be expensive if the state
  space is large; look for a pattern or a closed form.
- A Grundy number of 0 means losing, but it does not tell you
  *which* move wins — you still search for the move that makes
  the xor zero.

## Key Takeaways

- `g(position) = mex` of the Grundy numbers of all one-move
  successors; mex is the smallest non-negative integer missing
  from the set.
- Independent sub-games combine by xor; a position is losing
  exactly when the xor is 0.
- Verified by hand: Nim heaps `[3, 4, 5]` xor to `2`, so the first
  player wins (reduce heap 3 to 1 to make the xor 0).
- In the take-1-2-3 game, Grundy numbers repeat `0, 1, 2, 3`
  with period 4, so `n % 4 == 0` is losing.
- Only impartial games qualify — no different move sets, no draws,
  no hidden information.
