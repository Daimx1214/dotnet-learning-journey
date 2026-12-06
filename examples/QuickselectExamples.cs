// Quickselect demo: kth smallest element in O(n) average time.
//
// Partition the array around a pivot (Lomuto), then recurse into only
// the side that contains k. Each step discards a fraction of the array
// on average, so the total work is n + n/2 + n/4 + ... = 2n.
//
// Worked array (hand-checked against a full sort):
//   nums = [7, 10, 4, 3, 20, 15]
//   sorted = [3, 4, 7, 10, 15, 20]
//   k = 1 -> 3,  k = 3 -> 7,  k = 6 -> 20
//
// Run with: dotnet run   (single file, top-level statements, .NET 8)

int[] nums = { 7, 10, 4, 3, 20, 15 };

Console.WriteLine("=== Quickselect: kth smallest ===");
Console.WriteLine($"Array: [{string.Join(", ", nums)}]");
Console.WriteLine();

foreach (int k in new[] { 1, 3, 6 })
{
    int[] copy = (int[])nums.Clone(); // Quickselect mutates the array.
    int fast = Quickselect(copy, k);

    int[] sorted = (int[])nums.Clone();
    Array.Sort(sorted);
    int expected = sorted[k - 1];

    string verdict = fast == expected ? "MATCH" : "MISMATCH";
    Console.WriteLine($"k = {k}: quickselect = {fast}, sorted check = {expected}  -> {verdict}");
}

Console.WriteLine();
Console.WriteLine("Hand-checks: sorted = [3, 4, 7, 10, 15, 20], so k=1 -> 3, k=3 -> 7, k=6 -> 20.");

// --- Quickselect ----------------------------------------------------------

// k is 1-based: Quickselect(a, 1) returns the minimum.
static int Quickselect(int[] a, int k)
{
    int lo = 0, hi = a.Length - 1;
    while (true)
    {
        int p = Partition(a, lo, hi);
        if (p == k - 1) return a[p];
        if (p > k - 1) hi = p - 1;
        else lo = p + 1;
    }
}

// Lomuto partition: pivot is a[hi]; returns the pivot's final index.
static int Partition(int[] a, int lo, int hi)
{
    int pivot = a[hi];
    int i = lo;
    for (int j = lo; j < hi; j++)
    {
        if (a[j] < pivot)
        {
            (a[i], a[j]) = (a[j], a[i]);
            i++;
        }
    }
    (a[i], a[hi]) = (a[hi], a[i]);
    return i;
}
