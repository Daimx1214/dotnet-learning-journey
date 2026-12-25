# PageRank

PageRank scores nodes in a directed graph by importance, where importance
flows along links: a page is important if important pages link to it. It was
the original ranking idea behind Google search, and the same mathematics now
ranks social-network accounts, recommends products, and finds influential
nodes in citation graphs. The model is a random surfer who mostly follows
links but occasionally teleports to a random page, so the score of a page is
the long-run fraction of time the surfer spends on it.

## How It Works

With damping factor d (classically 0.85) and N pages, each page's rank is
PR(p) = (1 - d)/N + d · Σ PR(q)/outdeg(q), summed over pages q linking to p.
The first term is the teleport probability, shared equally; the second splits
each linking page's rank evenly among its outgoing links. Pages with no
outgoing links (dangling nodes) are usually treated as linking to every page,
so their rank does not leak out of the system. There is no need to solve the
equations directly: start with equal ranks and iterate the formula; it is a
contraction, so the values converge to a unique fixed point that sums to 1.
This is exactly the stationary distribution of a Markov chain.

## Worked Example

Three pages: A links to B and C, B links to C, and C links to A. With
d = 0.85 the teleport term is 0.15/3 = 0.05, and the update equations are
PR(A) = 0.05 + 0.85·PR(C), PR(B) = 0.05 + 0.85·PR(A)/2, and
PR(C) = 0.05 + 0.85·(PR(A)/2 + PR(B)). Starting from (1/3, 1/3, 1/3), one
iteration gives A = 0.333, B = 0.192, C = 0.475; the next gives
A = 0.454, B = 0.192, C = 0.355; the third gives A = 0.351, B = 0.243,
C = 0.406. The values oscillate while settling, converging to about
A = 0.388, B = 0.215, C = 0.397, which sums to 1. C edges out A because it
collects all of B's rank plus half of A's, while B only receives half of A's
and passes everything on. Note that in-link count alone (A: 1, B: 1, C: 2)
would not predict how close A and C finish.

```csharp
// Power iteration for PageRank. links[q] = pages that q points to.
static double[] PageRank(List<int>[] links, double d = 0.85, int iters = 100)
{
    int n = links.Length;
    var rank = Enumerable.Repeat(1.0 / n, n).ToArray();
    for (int it = 0; it < iters; it++)
    {
        var next = Enumerable.Repeat((1.0 - d) / n, n).ToArray();
        for (int q = 0; q < n; q++)
        {
            if (links[q].Count == 0) // dangling: spread over all pages
                for (int p = 0; p < n; p++) next[p] += d * rank[q] / n;
            else
                foreach (int p in links[q])
                    next[p] += d * rank[q] / links[q].Count;
        }
        rank = next;
    }
    return rank;
}
```

## Complexity and Pitfalls

Each iteration costs O(N + E) for N nodes and E edges, and convergence is
geometric with factor d, so a few dozen iterations usually suffice; huge
graphs need the sparse, distributed treatment. Pitfalls: forgetting dangling
nodes makes total rank shrink below 1 every iteration. A d too close to 1
converges slowly and lets rank pool in cycles and sink components; d too small
flattens everything toward uniform. PageRank also ignores link relevance and
content, which is why real search engines layer many more signals on top, and
why link farms try to game it.

## Key Takeaways

- PageRank is the stationary distribution of a surfer who follows links with
  probability d and teleports otherwise.
- In the three-page example the ranks converge to roughly A = 0.388,
  B = 0.215, C = 0.397, summing to 1.
- Importance is recursive: who links to you matters as much as how many do.
- Handle dangling nodes, pick d around 0.85, and iterate until the change is
  below a small tolerance.
