# PageRank: Ranking Nodes by Link Structure

PageRank scores nodes in a directed graph by importance flowing along
edges: a node is important if important nodes link to it. It was the
original ranking signal behind Google Search, and the same idea ranks
anything with a link structure, from web pages to citation networks.

## The random surfer model

Imagine a surfer who repeatedly clicks a random outgoing link from the
current page. With probability d (the damping factor, classically 0.85)
they follow a link; with probability 1 - d they get bored and teleport
to a uniformly random page. PageRank is the long-run fraction of time
the surfer spends on each page: the stationary distribution of that
random walk. Teleportation guarantees the walk can escape dead ends and
closed loops, so a unique stationary distribution exists.

## The rank equation

For page u with incoming links from pages v, where C(v) is v's number
of outgoing links and N is the total number of pages:

```text
PR(u) = (1 - d) / N  +  d * sum over v linking to u of PR(v) / C(v)
```

Each linker splits its rank equally among its outgoing links. The
(1 - d) / N term is the teleportation floor every page receives.

## Dangling nodes

A page with no outgoing links (a dangling node) would trap the surfer
and leak rank out of the system. The standard fix treats a dangling
node as linking to every page, so its rank is redistributed uniformly:
add d * (sum of dangling ranks) / N to every page each iteration.

## Worked example: power iteration

Graph of 4 pages: A -> B, B -> C, C -> A, C -> D, D -> C. So C has two
outgoing links; the others have one. No dangling nodes. With d = 0.85,
the teleport term is (1 - 0.85) / 4 = 0.0375. Start all ranks at 0.25
and iterate the equation (power iteration):

Iteration 1, computed page by page:

- A: 0.0375 + 0.85 * (PR(C)/2) = 0.0375 + 0.85 * 0.125 = 0.1437
- B: 0.0375 + 0.85 * PR(A) = 0.0375 + 0.85 * 0.25 = 0.2500
- C: 0.0375 + 0.85 * (PR(B) + PR(D)) = 0.0375 + 0.85 * 0.50 = 0.4625
- D: 0.0375 + 0.85 * (PR(C)/2) = 0.1437

Continuing (values rounded to 4 decimals; unrounded ranks sum to 1):

| Iteration | A      | B      | C      | D      |
|-----------|--------|--------|--------|--------|
| 0         | 0.2500 | 0.2500 | 0.2500 | 0.2500 |
| 1         | 0.1437 | 0.2500 | 0.4625 | 0.1437 |
| 2         | 0.2341 | 0.1597 | 0.3722 | 0.2341 |
| 3         | 0.1957 | 0.2365 | 0.3722 | 0.1957 |

C leads because both B and D point to it, and D itself is fed by C.
The values oscillate while settling; further iterations converge to a
fixed point where applying the equation changes nothing.

```python
def pagerank(out_links, d=0.85, iterations=100):
    nodes = list(out_links)
    n = len(nodes)
    rank = {u: 1 / n for u in nodes}
    for _ in range(iterations):
        dangling = sum(rank[u] for u in nodes if not out_links[u])
        new = {}
        for u in nodes:
            incoming = sum(rank[v] / len(out_links[v])
                           for v in nodes if u in out_links[v])
            new[u] = (1 - d) / n + d * (incoming + dangling / n)
        if max(abs(new[u] - rank[u]) for u in nodes) < 1e-9:
            return new
        rank = new
    return rank
```

## Convergence and personalization

Power iteration converges geometrically at a rate governed by d: larger
d means the walk follows links more, which is more faithful to the
graph but converges more slowly and is more sensitive to link farms.
Iteration stops when the largest change falls below a tolerance; exact
ranks are never needed, only a stable ordering.

Personalized PageRank replaces uniform teleportation with teleporting
to a chosen set of seed nodes. The result ranks nodes by proximity to
the seeds, which powers "related items" and local community detection:
bias the restart distribution, keep the same iteration.

## Pitfalls

- Forgetting dangling-node redistribution makes ranks sum to less than
  1 and sink-heavy graphs rank incorrectly.
- Multiple edges and self-loops need a deliberate policy; silently
  counting duplicates inflates rank.
- PageRank measures link importance only, not content quality or
  relevance to a query.

## Key Takeaways

- PageRank is the stationary distribution of a random walk with
  teleport probability 1 - d, classically d = 0.85.
- Compute it by power iteration, redistributing dangling rank uniformly.
- Personalizing the teleport distribution turns it into a proximity
  measure around seed nodes.
