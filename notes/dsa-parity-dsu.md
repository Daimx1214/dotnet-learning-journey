# DSU with Parity (Weighted Union-Find)

A plain Disjoint Set Union only remembers whether two elements are connected. A parity DSU (weighted union-find) additionally remembers a relationship between each element and its root: the xor (parity) between them. That makes it possible to process constraints of the form "x and y have the same colour" or "x and y have opposite colours" online, and to detect the moment a new constraint contradicts earlier ones. The classic application is checking bipartiteness incrementally as edges arrive.

## The Extra State

Each node stores `diff[x]`: the xor between x's value and its parent's value. The xor from x up to the root is the xor of `diff` along the path, which path compression maintains:

```python
parent = {}
diff = {}   # diff[x] = value[x] xor value[parent[x]]

def find(x):
    if parent.setdefault(x, x) == x:
        diff.setdefault(x, 0)
        return x
    orig = parent[x]
    root = find(orig)
    diff[x] ^= diff[orig]   # now diff[x] = value[x] xor value[root]
    parent[x] = root
    return root
```

After `find(x)`, `diff[x]` is the parity between x and its root, so for two nodes in the same tree the implied constraint is `value[x] xor value[y] = diff[x] xor diff[y]`.

## Union with a Constraint

To assert `value[x] xor value[y] = w` (w = 0 for "same", w = 1 for "different"):

```python
def union(x, y, w):
    rx, ry = find(x), find(y)
    if rx == ry:
        # already constrained: check consistency
        return (diff[x] ^ diff[y]) == w
    # attach rx under ry; choose diff[rx] so the constraint holds:
    # value[rx] xor value[ry] = diff[x] xor w xor diff[y]
    parent[rx] = ry
    diff[rx] = diff[x] ^ diff[y] ^ w
    return True
```

The return value is `False` exactly when the new constraint contradicts what is already known. (With union by size/rank, the same formula is adjusted for whichever root becomes the child; the derivation is identical.)

## Worked Example with a Contradiction

Process three constraints about variables a, b, c:

1. `a xor b = 1` (a and b differ) → union succeeds.
2. `b xor c = 1` (b and c differ) → union succeeds. Now a and c are in one tree, and the implied relation is `a xor c = (a xor b) xor (b xor c) = 1 xor 1 = 0`: a and c must be equal.
3. `a xor c = 1` (a and c differ) → `find` puts a and c in the same tree with implied parity 0, but the constraint demands 1, so `union` returns `False`: contradiction detected.

If step 3 instead asserted `a xor c = 0`, it would be accepted as consistent (it adds no new information). This is exactly online bipartiteness checking: each graph edge (u, v) is the constraint `colour[u] xor colour[v] = 1`, and the first `False` means the graph contains an odd cycle and is not bipartite.

## Beyond Parity

The same structure generalises to any group operation: store the "distance" or offset to the parent and combine along paths. Common variants are DSU with sums (difference constraints `value[y] - value[x] = w`, used in problems about relative positions or prefix sums) and DSU with xor values for bitwise constraints. The pattern is always: `find` accumulates the offset to the root, `union` solves for the offset between the two roots, and same-root unions become consistency checks.

## Pitfalls

- Forgetting to update `diff[x]` during path compression, or updating it after re-pointing the parent, corrupts every later query. Accumulate first, then compress.
- The union formula depends on the direction of attachment; if you attach ry under rx instead, the formula must be re-derived (for xor it happens to be symmetric, but for subtraction-based variants the sign flips).
- Recursion depth in `find` can overflow on long chains before compression kicks in; union by size/rank keeps trees shallow.
- A `False` result means the constraint set is inconsistent — decide up front whether to stop, ignore that constraint, or report it; the DSU state itself is unchanged by a rejected union.

## Key Takeaways

- Parity DSU stores each node's xor to its parent; path compression turns it into xor-to-root.
- `union(x, y, w)` asserts `value[x] xor value[y] = w` and returns `False` on contradiction.
- Edges as `xor = 1` constraints give online bipartiteness checking with odd-cycle detection.
- The same idea extends to additive difference constraints and other group operations.
