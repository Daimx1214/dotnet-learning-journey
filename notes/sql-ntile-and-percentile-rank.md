# SQL NTILE, PERCENT_RANK, and CUME_DIST

These window functions describe where a row sits within its partition: `NTILE`
splits rows into a requested number of buckets, `PERCENT_RANK` gives a relative
rank from 0 to 1, and `CUME_DIST` gives the fraction of rows at or below the
current row. They are handy for quartiles, top-percent reports, and percentile
style analysis without self-joins.

## NTILE Bucketing

`NTILE(n) OVER (ORDER BY ...)` divides the ordered rows into n buckets as evenly
as possible. When the row count does not divide evenly, the earlier buckets get
one extra row each. For 10 rows into 4 buckets: 10 / 4 = 2 remainder 2, so the
first 2 buckets get 3 rows and the rest get 2, giving sizes 3, 3, 2, 2. For 11
rows into 4 buckets the sizes are 3, 3, 3, 2, and 10 rows into 3 buckets gives
4, 3, 3.

```sql
SELECT StudentId, Score,
       NTILE(4) OVER (ORDER BY Score DESC) AS Quartile
FROM dbo.Results;
```

With 10 students, quartiles 1 and 2 contain 3 students each and quartiles 3 and
4 contain 2 each. Ties are not kept together: equal scores can land in different
buckets purely by position, so add a tiebreaker to `ORDER BY` if stable,
explainable buckets matter.

## PERCENT_RANK

`PERCENT_RANK` is defined as `(rank - 1) / (total rows - 1)`, where rank is the
`RANK()` of the row. The first row is always 0 and the last is always 1. For 5
distinct scores ranked 1 to 5, the values are (1-1)/4 = 0, (2-1)/4 = 0.25,
(3-1)/4 = 0.5, (4-1)/4 = 0.75, and (5-1)/4 = 1. A single-row partition returns
0, avoiding division by zero.

```sql
SELECT Score,
       PERCENT_RANK() OVER (ORDER BY Score) AS PercentRank
FROM dbo.Results;
```

Tied rows share a rank and therefore share a percent rank: with scores 10, 20,
20, 30, 40, both 20s have rank 2 and percent rank (2-1)/4 = 0.25, while 30 has
rank 4 (rank skips 3 after the tie) and percent rank (4-1)/4 = 0.75.

## CUME_DIST

`CUME_DIST` is the cumulative distribution: the number of rows with a value less
than or equal to the current row, divided by the total rows. For the same scores
10, 20, 20, 30, 40: 10 gives 1/5 = 0.2, each 20 gives 3/5 = 0.6 (both 20s and
the 10 are at or below 20), 30 gives 4/5 = 0.8, and 40 gives 5/5 = 1.0. Unlike
`PERCENT_RANK`, tied rows get the value of the last row in the tie group, and
the smallest value is never 0 unless the partition is empty.

```sql
SELECT Score,
       CUME_DIST() OVER (ORDER BY Score) AS CumulativeShare
FROM dbo.Results;
-- 10 -> 0.2, 20 -> 0.6, 20 -> 0.6, 30 -> 0.8, 40 -> 1.0
```

## Worked Example: Top Quartile Report

To list the top quartile of 10 students by score, wrap `NTILE` in a subquery,
because window functions cannot be filtered in the same `WHERE` clause:

```sql
SELECT StudentId, Score
FROM (
    SELECT StudentId, Score,
           NTILE(4) OVER (ORDER BY Score DESC) AS Quartile
    FROM dbo.Results
) AS ranked
WHERE Quartile = 1;
```

Bucket 1 holds 3 of the 10 students (sizes 3, 3, 2, 2), so the "top quartile"
is actually the top 30% here. When an exact percentage matters, filter on
`PERCENT_RANK` instead, remembering the first row is 0 and ties share values.

## Common Pitfalls

- Assuming NTILE buckets are equal; with remainders, early buckets are larger,
  and "quartile" can be 30% of a small set.
- Filtering on a window function in `WHERE`; use a subquery or CTE.
- Confusing `PERCENT_RANK` (starts at 0, rank-based) with `CUME_DIST` (starts
  above 0, count-based); they differ exactly where ties and endpoints matter.
- Forgetting `PARTITION BY` when percentiles should be per group, such as per
  class, rather than across the whole table.

## Key Takeaways

- NTILE(n) makes buckets as even as possible; extras go to the earliest buckets.
- 10 rows into 4 buckets gives sizes 3, 3, 2, 2.
- PERCENT_RANK = (rank - 1) / (rows - 1), ranging from 0 to 1.
- CUME_DIST = rows at or below current / total rows, ending at 1.0.
- Ties share PERCENT_RANK but take the tie group's end value in CUME_DIST.
