# Digit DP (DSA)

Digit DP counts numbers with a digit property — "how many numbers up to N contain digit 7?", "how many have an even digit sum?" — without iterating through all of them. The trick: process the number digit by digit, left to right, and memoize on the small state that matters: position, whether the prefix is already below N (`tight`), whether any non-leading-zero digit has been placed (`started`), and the property you are tracking.

## The State: Position, Tight, Started

Digits are handled one at a time, most significant first. Three flags carry everything the future needs to know about the past:

- `tight`: true while the prefix so far exactly equals N's prefix. While tight, the next digit can only go up to N's digit at this position; once you pick a smaller digit, `tight` becomes false and later digits can be anything 0–9.
- `started`: false while you have only placed leading zeros. This distinguishes the number 0 (or 5, written as 005) from a number that genuinely contains a 0 digit.
- The property state: for an even digit sum, the parity of the sum so far (0 or 1); for "contains digit 7", a flag for whether 7 has appeared.

With `tight = false`, the remaining count depends only on position, `started`, and the property state — so memoize on those and each state is computed once. The `tight = true` path is a single chain down the digits of N and is never memoized.

## Counting Numbers with an Even Digit Sum

```csharp
// Count numbers in [0, n] whose digits sum to an even number.
// State: pos (index into the digits of n), tight, started, sumParity.
long CountEvenDigitSum(long n)
{
    string s = n.ToString();
    var memo = new Dictionary<(int, bool, int), long>();

    long Dp(int pos, bool tight, bool started, int parity)
    {
        if (pos == s.Length)
            return (!started || parity == 0) ? 1 : 0; // 0 counts: empty sum is even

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
```

Two details are easy to get wrong. First, the number 0 itself: with `started = false` at the end, its digit sum is 0 (even), so it counts. Second, leading zeros must not feed the property — that is what `started` is for; without it, the number 5 would be counted as if its sum were 0 + 0 + 5.

## Worked Example

Count numbers in [0, 1000] with an even digit sum:

- Numbers 0–999 are exactly the 3-digit strings 000–999 (leading zeros allowed). Each position has 5 even digits and 5 odd digits, and the sum is even exactly when the count of odd digits is even. By symmetry — flipping the first digit toggles the parity — exactly half of the 1000 strings qualify: **500**.
- 1000 itself has digit sum 1 (odd), so it adds nothing.
- Total: **500**.

The DP agrees: `CountEvenDigitSum(1000)` returns 500, and a brute-force loop over 0..1000 confirms it. The DP runs in O(digits × states), so it handles N = 10^18 just as easily as N = 1000, where brute force is hopeless.

## Other Digit DP Properties

The same skeleton answers many questions — only the tracked state changes:

| Question | Extra state |
|---|---|
| Count numbers containing digit 7 | `hasSeven` flag |
| Count numbers with digit sum = K | running sum (0..9 × digits) |
| Count palindromic numbers | the digits chosen so far (build both halves) |
| Count numbers divisible by K | remainder mod K |
| Count numbers with no repeated digits | bitmask of digits used |

The pattern is always the same: `Dp(pos, tight, started, propertyState)`, memoize when `!tight`, and let the recursion enumerate digit choices. If the property state stays small (a parity, a flag, a remainder), the DP stays fast.

## Key takeaways

- Digit DP processes N's digits left to right, memoizing on (position, started, property state) once `tight` is false.
- `tight` limits digits to N's prefix while the prefix matches; `started` keeps leading zeros out of the property.
- Counting numbers ≤ 1000 with an even digit sum gives 500 (half of 000–999, plus nothing from 1000).
- The same skeleton handles "contains digit 7", "digit sum = K", and divisibility — only the tracked state changes.
- Complexity is O(digits × states), so it works for N up to 10^18 where brute force cannot.
