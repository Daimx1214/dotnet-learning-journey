# Generating Functions

A generating function encodes a whole sequence as the coefficients of a power
series: A(x) = a0 + a1 x + a2 x^2 + ... Instead of studying the sequence term
by term, you manipulate the series algebraically, and operations on series
correspond to operations on sequences. Multiplying two series convolves their
coefficients, which is exactly what counting problems need when a structure is
built from two independent parts. This turns recurrences and combinatorial
counts into algebra.

## Ordinary Generating Functions

The ordinary generating function (OGF) of a sequence is the series above.
Simple sequences have closed forms: 1, 1, 1, 1, ... gives 1 / (1 - x), and
1, 2, 3, 4, ... gives 1 / (1 - x)^2. The Fibonacci recurrence
F(n) = F(n-1) + F(n-2) with F(0) = 0, F(1) = 1 becomes an equation for its
generating function, F(x) = x / (1 - x - x^2), whose series expansion is
x + x^2 + 2x^3 + 3x^4 + 5x^5 + 8x^6 + ... Reading off coefficients recovers
the sequence.

The product rule is the workhorse: if C(x) = A(x) B(x), then
c_n = sum over i of a_i * b_(n-i). Combinatorially, choosing a structure of
total size n splits into a part of size i and a part of size n - i.

## Worked Example: Coin Change

Count ways to make amounts using unlimited coins of 1, 2, and 5. Each coin
denomination contributes a factor: ones give 1 + x + x^2 + ... = 1 / (1 - x),
twos give 1 / (1 - x^2), and fives give 1 / (1 - x^5). The answer for amount n
is the coefficient of x^n in 1 / ((1 - x)(1 - x^2)(1 - x^5)).

Expanding, the coefficients for amounts 0 to 5 are 1, 1, 2, 2, 3, 4. Amount 5
has 4 ways: 5, 2+2+1, 2+1+1+1, and 1+1+1+1+1. Amount 4 has 3 ways:
2+2, 2+1+1, and 1+1+1+1. In code, expanding the product is the classic
coin-change DP, where the outer loop over coins enforces "order of coins does
not matter":

```csharp
static int[] CoinWays(int[] coins, int maxAmount)
{
    var ways = new int[maxAmount + 1];
    ways[0] = 1;
    foreach (int coin in coins)
        for (int amount = coin; amount <= maxAmount; amount++)
            ways[amount] += ways[amount - coin];
    return ways;
}

// CoinWays(new[] { 1, 2, 5 }, 5) == { 1, 1, 2, 2, 3, 4 }
```

Swapping the loops (amount outer, coin inner) counts ordered compositions
instead, which corresponds to a different generating function,
1 / (1 - (x + x^2 + x^5)).

## Complexity and Pitfalls

Expanding a product of k factors up to degree n costs O(k n) for coin-style
factors, or O(n^2) for a general convolution of two arbitrary series (FFT
brings this to O(n log n)). Pitfalls: forgetting the empty selection, which is
why ways[0] = 1; confusing ordinary with exponential generating functions,
where labelled structures divide coefficients by n!; and assuming a closed
form is needed at all, when truncated series arithmetic in code is often the
practical answer. Coefficients also grow fast, so use `long` or `BigInteger`
for large n.

## Key Takeaways

- A generating function stores a sequence as power-series coefficients.
- Series multiplication equals convolution, matching "split into two parts"
  counting.
- Coin change is the coefficient extraction of a product like
  1 / ((1 - x)(1 - x^2)(1 - x^5)); amount 5 gives 4 ways with coins 1, 2, 5.
- Loop order in the DP decides combinations versus permutations.
