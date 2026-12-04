// Convex Hull Trick demo: minimum queries over a set of lines.
//
// A line is y = m * x + b. The Convex Hull Trick keeps only the lines that
// can ever be the minimum at some x (the lower envelope) and answers each
// query in amortised O(1) when lines are added in decreasing slope order
// and queries arrive in increasing x order.
//
// Worked set (hand-checked):
//   L1: y = 2x + 1,  L2: y = -x + 5,  L3: y = x - 2
//   x = 0 -> 1, 5, -2  -> min -2 (L3)
//   x = 3 -> 7, 2, 1   -> min  1 (L3)
//   x = 6 -> 13, -1, 4 -> min -1 (L2)
//
// Run with: dotnet run   (single file, top-level statements, .NET 8)

Console.WriteLine("=== Convex Hull Trick: minimum queries ===");
Console.WriteLine();

// Lines added in decreasing slope order: 2, 1, -1.
var cht = new ConvexHullTrick();
cht.AddLine(m: 2, b: 1, name: "L1: y = 2x + 1");
cht.AddLine(m: 1, b: -2, name: "L3: y = x - 2");
cht.AddLine(m: -1, b: 5, name: "L2: y = -x + 5");

foreach (long x in new long[] { 0, 3, 6 })
{
    var (value, line) = cht.QueryWithLine(x);
    Console.WriteLine($"x = {x}: minimum = {value}  (winning line: {line})");
}

Console.WriteLine();
Console.WriteLine("Hand-check at x = 3: L1 = 2*3+1 = 7, L2 = -3+5 = 2, L3 = 3-2 = 1 -> min 1 (L3).");
Console.WriteLine();

// --- DP optimisation example -------------------------------------------
// dp[i] = min over j < i of (dp[j] + (i - j)^2), dp[0] = 0.
// Hand-computed (brute force):
//   dp[1] = 0 + 1 = 1
//   dp[2] = min(0+4, 1+1) = 2
//   dp[3] = min(0+9, 1+4, 2+1) = 3
//   dp[4] = min(0+16, 1+9, 2+4, 3+1) = 4
//   dp[5] = min(0+25, 1+16, 2+9, 3+4, 4+1) = 5
// So dp[i] = i: stepping one index at a time is optimal (cost 1 per step).
//
// Rewrite: (i - j)^2 = i^2 - 2ij + j^2, so
//   dp[i] = i^2 + min over j of ((-2j) * i + (dp[j] + j^2)).
// Each j is a line with slope m = -2j and intercept b = dp[j] + j^2.
// Slopes decrease as j grows (0, -2, -4, ...) and queries x = i increase,
// so the monotonic deque version applies and the whole DP is O(n).

Console.WriteLine("=== DP optimisation: dp[i] = min_j (dp[j] + (i - j)^2) ===");
const int n = 5;
var dp = new long[n + 1];
var dpCht = new ConvexHullTrick();
dp[0] = 0;
dpCht.AddLine(m: 0, b: 0, name: "j=0"); // slope -2*0, intercept dp[0] + 0^2

for (int i = 1; i <= n; i++)
{
    long best = dpCht.Query(i);
    dp[i] = (long)i * i + best;
    Console.WriteLine($"dp[{i}] = {i}^2 + ({best}) = {dp[i]}");
    dpCht.AddLine(m: -2L * i, b: dp[i] + (long)i * i, name: $"j={i}");
}

Console.WriteLine();
Console.WriteLine($"Result: dp[5] = {dp[5]} (hand-computed: 5, by stepping 1 index at a time).");

// --- The trick itself ----------------------------------------------------

/// <summary>
/// Minimum queries over lines added in decreasing slope order,
/// queried in increasing x order. Amortised O(1) per operation.
/// </summary>
sealed class ConvexHullTrick
{
    private readonly List<Line> _lines = new();
    private int _head;

    private sealed record Line(long M, long B, string Name)
    {
        public long Eval(long x) => M * x + B;
    }

    public void AddLine(long m, long b, string name)
    {
        // Same slope as the previous line: keep only the lower intercept.
        if (_lines.Count > _head && _lines[^1].M == m)
        {
            if (_lines[^1].B <= b) return;
            _lines.RemoveAt(_lines.Count - 1);
        }

        var line = new Line(m, b, name);
        while (_lines.Count - _head >= 2 && IsBad(_lines[^2], _lines[^1], line))
            _lines.RemoveAt(_lines.Count - 1);
        _lines.Add(line);
    }

    public long Query(long x) => QueryWithLine(x).value;

    public (long value, string line) QueryWithLine(long x)
    {
        if (_lines.Count - _head == 0)
            throw new InvalidOperationException("No lines have been added.");

        while (_lines.Count - _head >= 2 &&
               _lines[_head].Eval(x) >= _lines[_head + 1].Eval(x))
            _head++;

        var best = _lines[_head];
        return (best.Eval(x), best.Name);
    }

    // l2 is unnecessary when intersection(l1, l2) >= intersection(l2, l3).
    // With decreasing slopes both denominators are positive, so the
    // cross-multiplied form keeps the inequality direction:
    //   (b2 - b1) * (m2 - m3) >= (b3 - b2) * (m1 - m2).
    private static bool IsBad(Line l1, Line l2, Line l3) =>
        (l2.B - l1.B) * (l2.M - l3.M) >= (l3.B - l2.B) * (l1.M - l2.M);
}
