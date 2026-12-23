# Stirling Numbers

Stirling numbers count two different ways of grouping objects. The Stirling
numbers of the second kind, written S(n, k), count the ways to split n labelled
items into k non-empty unlabelled groups. The unsigned Stirling numbers of the
first kind, written c(n, k), count permutations of n items that consist of
exactly k cycles. Both families appear whenever a counting problem has a
"grouping" or "cycle" structure, and both are computed with short recurrences
that make them a classic dynamic programming exercise.

## The Two Recurrences

For the second kind, look at item n. Either it forms its own group, giving
S(n-1, k-1) possibilities, or it joins one of the k existing groups formed by
the other items, giving k * S(n-1, k) possibilities:

```text
S(n, k) = k * S(n-1, k) + S(n-1, k-1)
```

For the first kind, look at item n in a permutation. Either it is a cycle by
itself, giving c(n-1, k-1), or it is inserted after any of the other n-1 items
inside an existing cycle, giving (n-1) * c(n-1, k):

```text
c(n, k) = (n-1) * c(n-1, k) + c(n-1, k-1)
```

The only difference is the multiplier: k versus n-1. Base cases are
S(0, 0) = c(0, 0) = 1, and zero whenever k = 0 < n or k > n.

## Worked Example

The row for n = 5 in the second kind is:

```text
S(5, 1) = 1, S(5, 2) = 15, S(5, 3) = 25, S(5, 4) = 10, S(5, 5) = 1
```

These sum to 52, the fifth Bell number, which counts all partitions of a
5-element set into any number of groups. For instance S(5, 3) = 25: the group
sizes must be 3+1+1 (10 ways to choose the triple) or 2+2+1 (15 ways), and
10 + 15 = 25.

The first-kind row for n = 5 is c(5, 1) = 24, c(5, 2) = 50, c(5, 3) = 35,
c(5, 4) = 10, c(5, 5) = 1. These sum to 120 = 5!, because every permutation
has some number of cycles between 1 and 5. As a spot check of the recurrence,
S(6, 3) = 3 * S(5, 3) + S(5, 2) = 3 * 25 + 15 = 90.

```csharp
static long Stirling2(int n, int k)
{
    var dp = new long[n + 1, k + 1];
    dp[0, 0] = 1;
    for (int i = 1; i <= n; i++)
        for (int j = 1; j <= Math.Min(i, k); j++)
            dp[i, j] = j * dp[i - 1, j] + dp[i - 1, j - 1];
    return dp[n, k];
}

// Stirling2(5, 3) == 25, Stirling2(6, 3) == 90
```

## Complexity and Pitfalls

The table costs O(nk) time and can be reduced to O(k) memory by keeping one
row, since each row only reads the previous one. The values grow extremely
fast, so `long` overflows quickly (S(20, 10) is already about 5.9e11, and
Bell numbers pass 2^63 around n = 26); use `BigInteger` when exact values for
large n matter. A common mistake is mixing up labelled and unlabelled groups:
if the k groups are labelled (say, k distinct teams), multiply S(n, k) by k!.
Another is using the signed Stirling numbers of the first kind, which carry a
factor of (-1)^(n-k) and appear in falling-factorial expansions.

## Key Takeaways

- S(n, k) counts set partitions into k unlabelled non-empty groups; c(n, k)
  counts permutations with k cycles.
- Both follow the same recurrence shape, differing only in the multiplier
  (k versus n-1).
- Row sums give Bell numbers and factorials respectively: 52 and 120 at n = 5.
- Watch for overflow and for labelled-versus-unlabelled group confusion.
