using System;
using System.Collections.Generic;

// Patience sorting for the Longest Increasing Subsequence (LIS).
//
// Deal each value onto piles: it goes on the leftmost pile whose top
// card is greater than or equal to it, or starts a new pile on the
// right if no pile qualifies. The number of piles at the end equals
// the length of the longest (strictly) increasing subsequence.
//
// Only the pile tops matter, and they always stay in increasing order,
// so the right pile is found with binary search: O(n log n) overall.
// tails[k] is the smallest possible ending value of an increasing
// subsequence of length k + 1.
//
// To also recover one actual LIS, each element remembers a predecessor:
// the element on top of the previous pile at the moment it was placed.
// Following predecessor links back from the last pile's top gives a
// valid increasing subsequence.
public class PatienceSortingExamples
{
    public static void Main()
    {
        Demo(new[] { 3, 1, 4, 1, 5, 9, 2, 6 });
        Demo(new[] { 9, 7, 5, 3, 1 });       // strictly decreasing: LIS length 1
        Demo(new[] { 1, 2, 3, 4, 5 });       // already sorted: LIS length = n
    }

    private static void Demo(int[] values)
    {
        int[] lis = LongestIncreasingSubsequence(values);
        Console.WriteLine(
            "[" + string.Join(", ", values) + "] -> LIS length " + lis.Length
            + ": [" + string.Join(", ", lis) + "]");
    }

    // Returns one longest strictly increasing subsequence of values.
    public static int[] LongestIncreasingSubsequence(int[] values)
    {
        // tailIndex[k] = index in values of the top card of pile k,
        // i.e. the smallest possible tail of an increasing subsequence
        // of length k + 1 seen so far.
        var tailIndex = new List<int>();

        // prev[i] = index of the predecessor of values[i] in the best
        // subsequence ending at i, or -1 if it starts a subsequence.
        int[] prev = new int[values.Length];

        for (int i = 0; i < values.Length; i++)
        {
            // Binary search: leftmost pile whose top is >= values[i].
            // Using >= (lower bound) is what makes the subsequence
            // strictly increasing: an equal value replaces a pile top
            // instead of extending it.
            int lo = 0, hi = tailIndex.Count;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (values[tailIndex[mid]] < values[i])
                    lo = mid + 1;
                else
                    hi = mid;
            }
            int pile = lo;

            // The predecessor is the current top of the previous pile.
            prev[i] = pile > 0 ? tailIndex[pile - 1] : -1;

            if (pile == tailIndex.Count)
                tailIndex.Add(i);      // extends the longest subsequence: new pile
            else
                tailIndex[pile] = i;   // smaller tail for this length
        }

        // Walk predecessor links back from the last pile's top.
        var result = new List<int>();
        if (tailIndex.Count > 0)
        {
            for (int i = tailIndex[tailIndex.Count - 1]; i != -1; i = prev[i])
                result.Add(values[i]);
            result.Reverse();
        }
        return result.ToArray();
    }
}
