using System;
using System.Collections.Generic;

// Digit DP: count numbers in [0, N] whose digits sum to an even number.
//
// Instead of iterating over every number, process N's digits left to right
// and memoize on the small state that matters:
//   pos     — index into the digits of N
//   tight   — true while the prefix so far exactly equals N's prefix
//             (while tight, the next digit may not exceed N's digit there)
//   started — false while only leading zeros have been placed, so leading
//             zeros never feed the digit sum
//   parity  — the digit sum so far, mod 2
// Once tight is false the remaining count depends only on (pos, started,
// parity), so each such state is computed once. Complexity is O(digits x
// states), so N = 10^18 is as easy as N = 1000.
//
// Hand-verified expected value for N = 1000:
//   Numbers 0..999 are the 3-digit strings 000..999. Each position has 5
//   even and 5 odd digits, and the sum is even exactly when the count of
//   odd digits is even. Flipping the first digit toggles the parity, so
//   exactly half of the 1000 strings qualify: 500. 1000 itself has digit
//   sum 1 (odd), adding nothing. Total = 500.
public static class Program
{
    // Count numbers in [0, n] whose digits sum to an even number.
    private static long CountEvenDigitSum(long n)
    {
        string s = n.ToString();
        var memo = new Dictionary<(int Pos, bool Started, int Parity), long>();

        long Dp(int pos, bool tight, bool started, int parity)
        {
            if (pos == s.Length)
                // 0 counts: with started == false the (empty) sum is 0, even.
                return (!started || parity == 0) ? 1 : 0;

            if (!tight && memo.TryGetValue((pos, started, parity), out long cached))
                return cached;

            int limit = tight ? s[pos] - '0' : 9;
            long total = 0;
            for (int d = 0; d <= limit; d++)
            {
                bool nextStarted = started || d != 0;
                int nextParity = nextStarted ? (parity + d) % 2 : parity;
                total += Dp(pos + 1, tight && d == limit, nextStarted, nextParity);
            }

            if (!tight)
                memo[(pos, started, parity)] = total;
            return total;
        }

        return Dp(0, true, false, 0);
    }

    private static int DigitSum(long n)
    {
        int sum = 0;
        while (n > 0)
        {
            sum += (int)(n % 10);
            n /= 10;
        }
        return sum;
    }

    public static void Main()
    {
        long n = 1000;
        long dpCount = CountEvenDigitSum(n);
        Console.WriteLine($"Numbers in [0, {n}] with an even digit sum: {dpCount}"); // 500

        // Brute-force cross-check for this small N.
        long bruteCount = 0;
        for (long i = 0; i <= n; i++)
        {
            if (DigitSum(i) % 2 == 0)
                bruteCount++;
        }
        Console.WriteLine($"Brute-force check: {bruteCount}"); // 500
        Console.WriteLine($"Match: {dpCount == bruteCount}");   // True

        // The same DP handles huge N instantly, where brute force cannot.
        // [0, 10^18 - 1] is 10^18 strings, exactly half with an even digit
        // sum; 10^18 itself has digit sum 1 (odd), adding nothing.
        Console.WriteLine($"Numbers in [0, 10^18] with an even digit sum: {CountEvenDigitSum(1_000_000_000_000_000_000)}"); // 500000000000000000
    }
}
