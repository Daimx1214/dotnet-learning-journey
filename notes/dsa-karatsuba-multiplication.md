# Karatsuba Multiplication: Three Multiplications Instead of Four

Grade-school multiplication of two n-digit numbers takes O(n^2) single-digit multiplications. For
centuries that looked fundamental, until Anatoly Karatsuba showed in 1960 that a divide-and-
conquer trick does better: split each number in half and compute the product with three half-size
multiplications instead of the obvious four. That small saving compounds at every level of
recursion and brings the complexity down to about O(n^1.585). It is the classic first example of
beating an "obviously optimal" algorithm.

## How it works

Split both numbers at m digits:

```text
x = a * 10^m + b        y = c * 10^m + d
x * y = ac * 10^(2m) + (ad + bc) * 10^m + bd
```

The naive expansion needs four products: ac, ad, bc, bd. Karatsuba's observation is that the
middle coefficient can be recovered from a third product:

```text
(a + b)(c + d) = ac + ad + bc + bd
ad + bc = (a + b)(c + d) - ac - bd
```

So only three multiplications are needed: ac, bd, and (a+b)(c+d). The rest is addition,
subtraction, and shifting by powers of ten (or, in binary implementations, by powers of two, which
are just bit shifts). Each of the three products is computed recursively the same way, until the
numbers are small enough that grade-school multiplication is faster.

## Worked example

Compute 1234 * 5678. Split at m = 2 digits: a = 12, b = 34, c = 56, d = 78.

- ac = 12 * 56 = 672
- bd = 34 * 78 = 2652
- (a + b)(c + d) = 46 * 134 = 6164
- Middle term: ad + bc = 6164 - 672 - 2652 = 2840

Recombine with shifts:

```text
x * y = 672 * 10^4 + 2840 * 10^2 + 2652
      = 6,720,000 + 284,000 + 2,652
      = 7,006,652
```

Checking directly: 1234 * 5678 = 7,006,652. Correct — and we did three 2-digit multiplications
instead of four. At this tiny size the saving is trivial, but recursion multiplies it: every level
replaces 4 subproblems with 3, so after k levels there are 3^k leaf multiplications instead of
4^k.

## C# sketch

```csharp
using System.Numerics;

static BigInteger Karatsuba(BigInteger x, BigInteger y)
{
    if (x < 1000 || y < 1000) return x * y; // grade-school base case
    int m = Math.Max(Digits(x), Digits(y)) / 2;
    BigInteger pow = BigInteger.Pow(10, m);
    BigInteger a = x / pow, b = x % pow;
    BigInteger c = y / pow, d = y % pow;

    BigInteger ac = Karatsuba(a, c);
    BigInteger bd = Karatsuba(b, d);
    BigInteger middle = Karatsuba(a + b, c + d) - ac - bd;
    return ac * pow * pow + middle * pow + bd;
}
```

`Digits` counts decimal digits (in a real implementation you would work in a power-of-two base,
where splitting is a shift and a mask). Note that a + b can be one digit longer than a, which the
recursion handles naturally.

## Complexity, uses, and pitfalls

The recurrence T(n) = 3T(n/2) + O(n) solves to O(n^(log2 3)) ≈ O(n^1.585), against O(n^2) for
grade school. For a 10,000-digit multiplication that is roughly a 40-fold reduction in leaf
multiplications. Karatsuba is the middle rung of a ladder: Toom-Cook generalises the trick to more
parts, and FFT-based methods (Schönhage-Strassen, and the 2019 Harvey-van der Hoeven result) reach
near O(n log n) for enormous inputs. Real big-integer libraries switch algorithms by size: grade
school for small numbers, Karatsuba in the middle, FFT for the largest. Python and Java's
`BigInteger`, for example, both use Karatsuba above a size threshold, which matters for
cryptography and arbitrary-precision maths.

Pitfalls to watch:

- Overhead: additions, subtractions, and allocations mean Karatsuba loses to
  grade school below a few dozen digits. The base-case threshold must be tuned.
- Signed inputs: handle signs outside the recursion and multiply magnitudes.
- Uneven lengths: split by the larger length and let the shorter number's high
  half be zero, or pad — but beware infinite recursion if m does not shrink.
- The middle term can be computed with values larger than the halves; that is
  expected and still correct.

## Key Takeaways

- Splitting numbers in half naively needs four products; Karatsuba needs three.
- The middle coefficient comes from (a+b)(c+d) - ac - bd.
- Complexity drops from O(n^2) to O(n^1.585), and the saving compounds per level.
- Big-integer libraries layer it between grade school and FFT methods by size.
