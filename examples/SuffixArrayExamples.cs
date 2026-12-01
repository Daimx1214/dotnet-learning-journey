// Suffix Array and LCP Array examples.
//
// Builds the suffix array of "banana" with the prefix-doubling
// algorithm, then the LCP (longest common prefix) array with Kasai's
// algorithm. Prints both arrays and the number of distinct substrings.
//
// Expected output:
//   Suffix array: 5, 3, 1, 0, 4, 2
//   LCP array: 0, 1, 3, 0, 0, 2
//   Distinct substrings: 15
//
// Distinct substrings = n*(n+1)/2 - sum(LCP) = 21 - 6 = 15.

using System;
using System.Collections.Generic;

string text = "banana";

int[] suffixArray = BuildSuffixArray(text);
int[] lcp = BuildLcpArray(text, suffixArray);

Console.WriteLine("Suffix array: " + string.Join(", ", suffixArray));
Console.WriteLine("LCP array: " + string.Join(", ", lcp));

int n = text.Length;
int totalSubstrings = n * (n + 1) / 2;
int lcpSum = 0;
foreach (int value in lcp)
{
    lcpSum += value;
}

Console.WriteLine($"Distinct substrings: {totalSubstrings - lcpSum}");

// Prefix-doubling: sort suffixes by their first 1, 2, 4, 8, ... characters.
// Each round re-ranks suffixes using the ranks from the previous round,
// so the sort key for a suffix at position i is the pair
// (rank[i], rank[i + k]) where k is the current prefix length.
static int[] BuildSuffixArray(string s)
{
    int n = s.Length;
    int[] sa = new int[n];
    int[] rank = new int[n];
    int[] temp = new int[n];

    for (int i = 0; i < n; i++)
    {
        sa[i] = i;
        rank[i] = s[i]; // initial rank = the character itself
    }

    for (int k = 1; k < n; k *= 2)
    {
        // Sort by (rank[i], rank[i + k]); a missing second half ranks as -1,
        // so shorter suffixes sort before longer ones with the same prefix.
        Array.Sort(sa, (a, b) =>
        {
            int cmp = rank[a].CompareTo(rank[b]);
            if (cmp != 0) return cmp;
            int ra = a + k < n ? rank[a + k] : -1;
            int rb = b + k < n ? rank[b + k] : -1;
            return ra.CompareTo(rb);
        });

        // Re-rank: equal pairs get the same new rank.
        temp[sa[0]] = 0;
        for (int i = 1; i < n; i++)
        {
            int prev = sa[i - 1];
            int curr = sa[i];
            bool same = rank[prev] == rank[curr]
                && (prev + k < n ? rank[prev + k] : -1)
                   == (curr + k < n ? rank[curr + k] : -1);
            temp[curr] = temp[prev] + (same ? 0 : 1);
        }
        Array.Copy(temp, rank, n);

        // All ranks distinct means the order is final.
        if (rank[sa[n - 1]] == n - 1) break;
    }

    return sa;
}

// Kasai's algorithm: walks the suffixes in text order, keeping the
// previous LCP value and shrinking it by at most one each step,
// which makes the whole computation O(n).
static int[] BuildLcpArray(string s, int[] sa)
{
    int n = s.Length;
    int[] lcp = new int[n];
    int[] inverse = new int[n]; // inverse[sa[i]] = i

    for (int i = 0; i < n; i++)
    {
        inverse[sa[i]] = i;
    }

    int h = 0;
    for (int i = 0; i < n; i++)
    {
        int pos = inverse[i];
        if (pos == 0)
        {
            lcp[pos] = 0; // first suffix in sorted order has no predecessor
        }
        else
        {
            int j = sa[pos - 1];
            while (i + h < n && j + h < n && s[i + h] == s[j + h])
            {
                h++;
            }
            lcp[pos] = h;
            if (h > 0) h--; // the next suffix shares at least h - 1 characters
        }
    }

    return lcp;
}
