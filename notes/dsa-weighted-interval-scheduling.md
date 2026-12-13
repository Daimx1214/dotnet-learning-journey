# Weighted Interval Scheduling

Each job has a start, a finish, and a value (weight). Jobs that overlap
cannot both be taken. Goal: a set of non-overlapping jobs with maximum
total value. Unlike the unweighted version, greedy by earliest finish
fails — a short cheap job can block a long valuable one — so we use
dynamic programming.

## Setup: Sort and Compute p(j)

Sort jobs by finish time, numbered `1..n`. For each job `j`, let `p(j)` be
the largest index `i < j` whose job finishes at or before job `j` starts
(`finish[i] <= start[j]`), or 0 if none. Because finishes are sorted,
`p(j)` is found with binary search over the finish times: `O(log n)` each.

## The DP Recurrence

Let `OPT(j)` be the best total value using only jobs `1..j`. Either job
`j` is skipped, giving `OPT(j - 1)`, or taken, giving its value plus the
best over jobs compatible with it:

```text
OPT(0) = 0
OPT(j) = max(v[j] + OPT(p(j)), OPT(j - 1))
```

```csharp
static int[] ComputeOpt(Job[] jobs, int[] p) // jobs 1-based, sorted by finish
{
    var opt = new int[jobs.Length];
    for (var j = 1; j < jobs.Length; j++)
        opt[j] = Math.Max(jobs[j].Value + opt[p[j]], opt[j - 1]);
    return opt;
}
```

To reconstruct the chosen set, walk back from `j = n`: if
`v[j] + OPT(p(j)) >= OPT(j - 1)`, take job `j` and jump to `p(j)`;
otherwise skip to `j - 1`. Total time `O(n log n)`, space `O(n)`.

## Worked Example

Jobs (start, finish, value), already sorted by finish:

```text
j   start finish value  p(j)  OPT(j)
1   1     4      5      0     max(5+0, 0)   = 5
2   3     5      6      0     max(6+0, 5)   = 6
3   0     6      5      0     max(5+0, 6)   = 6
4   4     7      4      1     max(4+5, 6)   = 9
5   3     8      11     0     max(11+0, 9)  = 11
6   5     9      2      2     max(2+6, 11)  = 11
7   6     10     4      3     max(4+6, 11)  = 11
8   8     11     4      5     max(4+11, 11) = 15
```

Check `p(4) = 1` because job 1 finishes at 4, exactly when job 4 starts;
`p(6) = 2` because job 2 finishes at 5 and job 3 finishes at 6, after job
6 starts. Reconstruction from `j = 8`: take job 8 (4 + OPT(5) = 15 beats
11), jump to `p(8) = 5`: take job 5 (11 beats OPT(4) = 9), jump to
`p(5) = 0`, done. Optimum is jobs {5, 8} with total value 15 — note the
greedy earliest-finish set {1, 4, 7} is worth only 13.

## Pitfalls

- Compatibility convention: decide whether `finish == start` is allowed
  (usually yes) and use it consistently in `p(j)`.
- Sorting by start time instead of finish breaks both `p(j)` binary search
  and the recurrence.
- Ties in reconstruction (`>=` vs `>`) change which optimal set you get,
  not its value; pick one deliberately.
- With resource constraints beyond one machine (k identical machines), this
  DP no longer applies directly — that becomes min-cost flow.

## Key Takeaways

- Sort by finish; `p(j)` = last compatible job before `j`, via binary search.
- `OPT(j) = max(v[j] + OPT(p(j)), OPT(j - 1))` — take it or skip it.
- Reconstruct by walking back through the choices; `O(n log n)` overall.
- Greedy earliest-finish is optimal only when all values are equal.
