# Link-Cut Tree

A link-cut tree (LCT) maintains a **dynamic forest** — a collection
of trees whose edges change over time — and answers path queries on
it. It supports, all in O(log n) amortized time:

- `Link(u, v)` — add an edge between two trees.
- `Cut(u, v)` — remove the edge between `u` and `v`.
- `Connected(u, v)` — are `u` and `v` in the same tree?
- Path aggregates — sum, minimum, maximum (or any invertible
  operation) over the nodes on the path between `u` and `v`.

Heavy-light decomposition (HLD) answers the same path queries, but
only on a **static** tree. The moment edges are added or removed,
HLD breaks; a link-cut tree is the tool for the dynamic case.

## The Core Idea: Preferred Paths

A link-cut tree represents each tree as a set of **preferred paths**.
Each preferred path is stored in a splay tree keyed by depth, so the
nodes on one path are contiguous in the splay. A node's *preferred
child* is the child on the path to the last accessed node; switching
the preferred child is what makes paths change as queries move
around. The whole structure is a "tree of splay trees": splay trees
hold the paths, and parent pointers between splay trees hold the
forest together.

The one operation that does the real work is `Access(v)`:

```
Access(v):
    last = null
    for (u = v; u != null; u = parent[u]):   // parent = path-parent
        splay(u)
        u.right = last                         // switch preferred child
        update(u)
        last = u
    splay(v)
```

After `Access(v)`, the path from the tree root down to `v` is a single
splay tree, and `v` is its deepest node. Every other operation is
built on `Access`:

```csharp
// Make v the root of its tree (reroot), so the path u..v is exposed.
static void MakeRoot(Node v)
{
    Access(v);
    v.Reversed ^= true; // Lazy reverse flag on the splay.
}

// Expose the path u..v: after this, v's splay holds exactly that path.
static void ExposePath(Node u, Node v)
{
    MakeRoot(u);
    Access(v);
}

// Aggregate over the path u..v (sum, min, max — whatever Node stores).
static long PathSum(Node u, Node v)
{
    ExposePath(u, v);
    return v.SubtreeSum; // v is the root of the exposed path's splay.
}

static void Link(Node u, Node v)   // Connect two different trees.
{
    MakeRoot(u);
    if (FindRoot(v) != u) u.Parent = v;
}

static void Cut(Node u, Node v)    // Remove the edge u-v.
{
    MakeRoot(u);
    Access(v);
    // After access, v's left child is u when the edge exists.
    if (v.Left == u) { v.Left.Parent = null; v.Left = null; Update(v); }
}

static Node FindRoot(Node v)
{
    Access(v);
    while (v.Left is not null) { Push(v); v = v.Left; }
    Splay(v);
    return v;
}
```

## The Moving Parts

- **Splay tree per path:** standard splay with lazy propagation
  for the reverse flag (rerooting flips a whole path) and for the
  aggregate (sum/min/max over the splay subtree).
- **Path-parent pointers:** a splay root's parent pointer points to
  the node in the *other* splay tree that owns it — this is what
  `Access` follows when it walks up the forest.
- **`IsRoot` test:** a node is the root of its splay when its parent
  does not have it as a left/right child. This distinguishes splay
  parents from path-parents and is the easiest detail to get wrong.

## When to Use It

- Dynamic connectivity with path queries: dynamic MST problems
  ("maintain the minimum spanning forest as edges are added and
  removed"), dynamic tree path queries, network flow on changing
  graphs.
- Any problem where the tree itself changes between queries and HLD
  cannot be rebuilt fast enough.

## Trade-Offs

- **Implementation cost:** an LCT is one of the longest data
  structures to write correctly — splay with lazy reverse, path
  parents, and the `IsRoot` distinction. Budget debugging time.
- **Amortized, not worst-case:** O(log n) is amortized; a single
  operation can be slower, though the total stays bounded.
- **Constant factors:** splay trees are pointer-heavy. For a static
  tree, HLD with a Fenwick tree or segment tree is simpler and
  faster. Reach for an LCT only when the tree genuinely changes.
- If the problem only needs connectivity (no path aggregates), a
  simpler dynamic-connectivity structure or offline divide-and-conquer
  (segment tree over time + rollback DSU) is usually the better call.

## Key Takeaways

- A link-cut tree maintains a dynamic forest: edges can be added
  and removed while path queries keep working in O(log n) amortized.
- `Access(v)` exposes the root-to-`v` path as one splay tree; link,
  cut, reroot and path aggregates are all built on it.
- The lazy reverse flag is what makes rerooting possible — it flips
  a whole preferred path in O(1).
- Use HLD for a static tree (simpler, faster); reach for an LCT
  only when the tree itself changes between queries.
- The `IsRoot` test — distinguishing splay parents from path
  parents — is the detail most implementations get wrong.
