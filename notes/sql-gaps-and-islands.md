# Gaps-and-Islands Problems

A **gaps-and-islands** problem asks for the consecutive runs
(islands) inside a sequence, and the holes (gaps) between them.
Typical cases: streaks of consecutive login days, ranges of
unbroken sequential IDs, periods when a machine was continuously
up, or date ranges covered by a subscription. A self-join can
find them, but the clean solution uses one window function.

## The ROW_NUMBER() Difference Trick

Take the values in order, number them with `ROW_NUMBER()`, and
subtract the row number from the value. Inside one island the
value and the row number grow by the same step, so the
difference stays constant; when a gap breaks the run, the
difference jumps. Grouping by that difference gives the islands.

For dates, subtract the row number as a number of days with
`DATEADD`. For plain integers (IDs), subtract directly.

```sql
CREATE TABLE Logins (LoginDate date PRIMARY KEY);

INSERT INTO Logins VALUES
    ('2026-12-01'), ('2026-12-02'), ('2026-12-03'),
    ('2026-12-05'), ('2026-12-06'),
    ('2026-12-08');

WITH Numbered AS (
    SELECT
        LoginDate,
        ROW_NUMBER() OVER (ORDER BY LoginDate) AS rn
    FROM Logins
),
Grouped AS (
    SELECT
        LoginDate,
        DATEADD(DAY, -rn, LoginDate) AS grp
    FROM Numbered
)
SELECT
    MIN(LoginDate) AS IslandStart,
    MAX(LoginDate) AS IslandEnd,
    COUNT(*)       AS Days
FROM Grouped
GROUP BY grp
ORDER BY IslandStart;
```

## Worked Example

Trace the difference `LoginDate - rn` (in days) row by row:

| LoginDate  | rn | LoginDate − rn days | grp        |
|------------|----|---------------------|------------|
| 2026-12-01 | 1  | 2026-11-30          | 2026-11-30 |
| 2026-12-02 | 2  | 2026-11-30          | 2026-11-30 |
| 2026-12-03 | 3  | 2026-11-30          | 2026-11-30 |
| 2026-12-05 | 4  | 2026-12-01          | 2026-12-01 |
| 2026-12-06 | 5  | 2026-12-01          | 2026-12-01 |
| 2026-12-08 | 6  | 2026-12-02          | 2026-12-02 |

Check the arithmetic: Dec 1 minus 1 day is Nov 30; Dec 2 minus
2 days is Nov 30; Dec 3 minus 3 days is Nov 30 — one island.
Dec 5 minus 4 days is Dec 1; Dec 6 minus 5 days is Dec 1 — a
second island. Dec 8 minus 6 days is Dec 2 — a lone day. The
query returns:

| IslandStart | IslandEnd  | Days |
|-------------|------------|------|
| 2026-12-01  | 2026-12-03 | 3    |
| 2026-12-05  | 2026-12-06 | 2    |
| 2026-12-08  | 2026-12-08 | 1    |

Three islands, three days in the longest streak. The gaps are
Dec 4 and Dec 7 — the days with no login.

## Why the Difference Stays Constant

Inside an island, consecutive dates differ by exactly 1 day,
and consecutive row numbers differ by exactly 1, so
`date - rn` is unchanged from one row to the next. A gap of
`g` missing days makes the date jump by `g + 1` while `rn`
still rises by 1, so the difference jumps by `g`. That jump is
what separates one island from the next, and it works for any
gap size.

## Variations

- **Integer sequences**: for IDs `1, 2, 3, 7, 8`, group by
  `Id - ROW_NUMBER() OVER (ORDER BY Id)`. The islands are
  `[1, 3]` and `[7, 8]`; the missing IDs are `4, 5, 6`.
- **Per-group islands**: add `PARTITION BY UserId` to the
  `ROW_NUMBER()` and to the final `GROUP BY` to find each
  user's login streaks separately.
- **Gaps instead of islands**: the complement — find the
  missing values. One way is to generate the full range (a
  numbers table or recursive CTE) and anti-join it against the
  data. Another is to use `LEAD()` over the island ends: the
  gap after an island runs from `IslandEnd + 1` to the next
  `IslandStart - 1`.
- **Sessionisation by time gap**: for timestamps, the same
  trick works with a threshold — flag a new session when the
  gap to the previous row exceeds N minutes, then use a running
  `SUM()` over the flag as the session id.

## When to Use It

- Login streaks, attendance streaks, and "longest consecutive
  run" reports.
- Finding missing invoice numbers or IDs in a sequence.
- Collapsing daily rows into continuous coverage periods
  (subscriptions, machine uptime, employee leave).
- Any "consecutive" question over an ordered sequence.

## Trade-Offs

- The trick assumes the sequence has no duplicates; a
  duplicate date or ID breaks the arithmetic. Deduplicate
  first (`SELECT DISTINCT`) or make the column unique.
- It finds islands in one pass, but the grouping still needs a
  sort, so index the ordered column on large tables.
- For irregular thresholds (e.g. "a session ends after 30
  minutes of inactivity") the flag-and-running-sum variant is
  clearer than the difference trick.

## Key Takeaways

- Gaps-and-islands problems ask for the consecutive runs in a
  sequence; the standard solution is the `ROW_NUMBER()`
  difference trick.
- `value - ROW_NUMBER()` is constant inside an island and
  jumps at every gap, so grouping by it yields the islands.
- On logins Dec 1, 2, 3, 5, 6, 8, the islands are Dec 1–3
  (3 days), Dec 5–6 (2 days), and Dec 8 (1 day); the gaps are
  Dec 4 and Dec 7.
- The same trick works for integer IDs (`Id - rn`) and, with
  `PARTITION BY`, per user or per group.
- Deduplicate first: duplicate values break the arithmetic.
