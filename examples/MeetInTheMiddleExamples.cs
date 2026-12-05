// Meet-in-the-middle demo: count subsets of an array that sum to a target.
//
// Split the array into two halves, enumerate all subset sums of each half
// (2^(n/2) per half), sort one half, and for each sum x in the other half
// count how many sums equal target - x. Every subset of the whole array is
// a left subset plus a right subset, so each subset is counted exactly once.
//
// Worked set (hand-checked, verified by brute force over all 64 subsets):
//   nums = [3, 34, 4, 12, 5, 2]
//   target  9 -> 2 subsets: {4, 5}, {3, 4, 2}
//   target 14 -> 2 subsets: {12, 2}, {3, 4, 5, 2}
//   target  0 -> 1 subset:  {} (the empty set)
//
// Run with: dotnet run   (single file, top-level statements, .NET 8)

int[] nums = { 3, 34, 4, 12, 5, 2 };

Console.WriteLine("=== Meet-in-the-middle: subset-sum counting ===");
Console.WriteLine($"Array: [{string.Join(", ", nums)}] (n = {nums.Length})");
Console.WriteLine();

foreach (int target in new[] { 9, 14, 0 })
{
    long fast = CountSubsetsMeetInTheMiddle(nums, target);
    long brute = CountSubsetsBruteForce(nums, target);
    string verdict = fast == brute ? "MATCH" : "MISMATCH";
    Console.WriteLine($"target {target,3}: meet-in-the-middle = {fast}, brute force = {brute}  -> {verdict}");
}

Console.WriteLine();
Console.WriteLine("Hand-checks: target 9  -> {4,5} and {3,4,2} = 2.");
Console.WriteLine("             target 14 -> {12,2} and {3,4,5,2} = 2.");
Console.WriteLine("             target 0  -> {} = 1 (empty set only).");

// --- Meet-in-the-middle --------------------------------------------------

static long CountSubsetsMeetInTheMiddle(int[] nums, int target)
{
    int mid = nums.Length / 2;
    List<long> left = SubsetSums(nums[..mid]);
    List<long> right = SubsetSums(nums[mid..]);
    right.Sort();

    long count = 0;
    foreach (long x in left)
    {
        // Number of right-half sums equal to target - x.
        // LowerBound/UpperBound handle duplicate sums correctly.
        int lo = LowerBound(right, target - x);
        int hi = UpperBound(right, target - x);
        count += hi - lo;
    }
    return count;
}

// All 2^k subset sums of a (built iteratively: each element doubles the list).
static List<long> SubsetSums(int[] a)
{
    var sums = new List<long> { 0 };
    foreach (int v in a)
    {
        int m = sums.Count;
        for (int i = 0; i < m; i++) sums.Add(sums[i] + v);
    }
    return sums;
}

// First index with value >= target (standard binary search).
static int LowerBound(List<long> sorted, long target)
{
    int lo = 0, hi = sorted.Count;
    while (lo < hi)
    {
        int m = lo + (hi - lo) / 2;
        if (sorted[m] < target) lo = m + 1;
        else hi = m;
    }
    return lo;
}

// First index with value > target.
static int UpperBound(List<long> sorted, long target)
{
    int lo = 0, hi = sorted.Count;
    while (lo < hi)
    {
        int m = lo + (hi - lo) / 2;
        if (sorted[m] <= target) lo = m + 1;
        else hi = m;
    }
    return lo;
}

// --- Brute force (verification) ------------------------------------------

// Enumerate all 2^n subsets with a bitmask and count those summing to target.
static long CountSubsetsBruteForce(int[] nums, int target)
{
    long count = 0;
    int total = 1 << nums.Length; // 2^6 = 64 subsets
    for (int mask = 0; mask < total; mask++)
    {
        long sum = 0;
        for (int i = 0; i < nums.Length; i++)
            if ((mask & (1 << i)) != 0) sum += nums[i];
        if (sum == target) count++;
    }
    return count;
}
