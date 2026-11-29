// Fenwick tree (Binary Indexed Tree) for prefix sums and range sums.
// Runnable console program: dotnet run
// Expected output: prefix sums 0, 3, 5, 4, 10, 15, 19, 16, 19;
// RangeSum(3, 6) = 14; after Add(3, 2): RangeSum(3, 6) = 16, total = 21.

using System;

namespace DotnetLearningJourney.Examples
{
    // A Fenwick tree stores cumulative sums so that a point update and a
    // prefix-sum query both run in O(log n). The tree array is 1-based:
    // tree[i] holds the sum of a range of length lowbit(i) ending at i,
    // where lowbit(i) = i & -i (the lowest set bit of i).
    public sealed class FenwickTree
    {
        private readonly int[] _tree;
        private readonly int _size;

        // O(n) build: copy the values, then propagate each element's
        // contribution to its parent (index + lowbit(index)).
        public FenwickTree(int[] values)
        {
            _size = values.Length;
            _tree = new int[_size + 1];
            for (int i = 0; i < _size; i++)
            {
                _tree[i + 1] = values[i];
            }
            for (int i = 1; i <= _size; i++)
            {
                int parent = i + (i & -i);
                if (parent <= _size)
                {
                    _tree[parent] += _tree[i];
                }
            }
        }

        public int Size => _size;

        // Adds delta to the element at 1-based index, updating O(log n) nodes.
        public void Add(int index, int delta)
        {
            if (index < 1 || index > _size)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            for (int i = index; i <= _size; i += i & -i)
            {
                _tree[i] += delta;
            }
        }

        // Sum of the first index elements (1-based), i.e. values[0..index).
        public int PrefixSum(int index)
        {
            if (index < 0 || index > _size)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            int sum = 0;
            for (int i = index; i > 0; i -= i & -i)
            {
                sum += _tree[i];
            }
            return sum;
        }

        // Sum of values[l..r] with 1-based inclusive bounds.
        public int RangeSum(int left, int right)
        {
            if (left < 1 || right > _size || left > right)
            {
                throw new ArgumentOutOfRangeException(
                    "Range must satisfy 1 <= left <= right <= Size.");
            }
            return PrefixSum(right) - PrefixSum(left - 1);
        }
    }

    public static class FenwickTreeExamples
    {
        public static void Main()
        {
            // Array (1-based positions): [3, 2, -1, 6, 5, 4, -3, 3].
            int[] values = { 3, 2, -1, 6, 5, 4, -3, 3 };
            var fenwick = new FenwickTree(values);

            Console.WriteLine("Prefix sums:");
            for (int i = 0; i <= values.Length; i++)
            {
                Console.WriteLine($"  PrefixSum({i}) = {fenwick.PrefixSum(i)}");
            }

            int range = fenwick.RangeSum(3, 6);
            Console.WriteLine($"RangeSum(3, 6) = {range}");

            // Expected prefix sums: 0, 3, 5, 4, 10, 15, 19, 16, 19.
            // Expected RangeSum(3, 6) = -1 + 6 + 5 + 4 = 14.
            bool correct = fenwick.PrefixSum(0) == 0
                && fenwick.PrefixSum(1) == 3
                && fenwick.PrefixSum(2) == 5
                && fenwick.PrefixSum(3) == 4
                && fenwick.PrefixSum(4) == 10
                && fenwick.PrefixSum(5) == 15
                && fenwick.PrefixSum(6) == 19
                && fenwick.PrefixSum(7) == 16
                && fenwick.PrefixSum(8) == 19
                && range == 14;
            Console.WriteLine(correct
                ? "Check passed: prefix sums and RangeSum(3, 6) = 14 as expected."
                : "Check FAILED: unexpected prefix sums or range sum.");

            // Point update: add 2 to the element at 1-based index 3 (-1 -> 1).
            fenwick.Add(3, 2);
            int rangeAfter = fenwick.RangeSum(3, 6);
            int totalAfter = fenwick.PrefixSum(8);
            Console.WriteLine("After Add(3, 2):");
            Console.WriteLine($"  RangeSum(3, 6) = {rangeAfter}");
            Console.WriteLine($"  Total (PrefixSum(8)) = {totalAfter}");

            // Expected after the update: RangeSum(3, 6) = 1 + 6 + 5 + 4 = 16,
            // total = 19 + 2 = 21.
            bool correctAfter = rangeAfter == 16 && totalAfter == 21;
            Console.WriteLine(correctAfter
                ? "Check passed: RangeSum(3, 6) = 16 and total = 21 as expected."
                : "Check FAILED: unexpected values after Add(3, 2).");
        }
    }
}
