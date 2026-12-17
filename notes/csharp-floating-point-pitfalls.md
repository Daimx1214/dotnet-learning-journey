# Floating-Point Pitfalls in C#

C#'s `float` and `double` types store numbers in binary floating point (IEEE 754). Most decimal fractions have no exact binary representation, just as 1/3 has no exact decimal representation. The stored value is the nearest representable approximation, and arithmetic on those approximations produces results that surprise anyone expecting decimal behaviour.

## The Classic Example

```csharp
double a = 0.1 + 0.2;
Console.WriteLine(a);            // 0.30000000000000004
Console.WriteLine(a == 0.3);     // False
```

Neither 0.1 nor 0.2 is exact in binary, so their sum is not exactly the approximation of 0.3 either. This is not a C# bug; every language using IEEE 754 doubles behaves the same way.

## Comparing for Equality

Never compare computed floating-point values with `==`. Compare whether they are close enough for your purpose, using a tolerance (epsilon) scaled to the magnitude of the numbers involved:

```csharp
static bool NearlyEqual(double x, double y, double epsilon = 1e-9)
    => Math.Abs(x - y) <= epsilon * Math.Max(1.0, Math.Max(Math.Abs(x), Math.Abs(y)));

Console.WriteLine(NearlyEqual(0.1 + 0.2, 0.3)); // True
```

A fixed epsilon like `1e-9` works near zero but is meaningless for values around 1e12, where adjacent doubles are already spaced more than 0.0001 apart. Scaling the tolerance with magnitude, as above, handles both ends.

## Precision Limits

A `double` has about 15–17 significant decimal digits; a `float` has about 7. Integers are exact in a `double` only up to 2^53 (9,007,199,254,740,992); beyond that, adding 1 changes nothing:

```csharp
double big = 9007199254740992.0; // 2^53
Console.WriteLine(big + 1 == big); // True — the +1 is lost
```

This matters when IDs or timestamps are squeezed into floating-point types, for example in JSON payloads consumed by JavaScript, where every number is a double.

## Money Belongs in Decimal

For currency and other base-10 quantities, use `decimal`, which represents decimal fractions exactly (up to 28–29 significant digits) at the cost of speed:

```csharp
decimal price = 0.1m + 0.2m;
Console.WriteLine(price);         // 0.3
Console.WriteLine(price == 0.3m); // True
```

Use `double` for measurements, physics, graphics, and statistics, where tiny representation errors are irrelevant. Use `decimal` for money, invoicing, and anything that must match human decimal arithmetic exactly. Also watch for special values: division by zero with doubles yields `Infinity` or `NaN` rather than throwing, and `NaN` is not equal to itself, so check with `double.IsNaN(x)` instead of comparisons.

Rounding for display is a separate concern from the stored value. Formatting with `ToString("F2")` rounds for humans but does not change the underlying approximation, so two values that print identically can still differ. When a value must be rounded for real — for example, a tax amount to whole cents — round explicitly with `Math.Round(value, 2, MidpointRounding.AwayFromZero)` (or banker's rounding, `MidpointRounding.ToEven`, where regulations require it) and store the rounded result, ideally as `decimal`.

Repeated addition also accumulates error: adding 0.01 a thousand times in a `double` does not give exactly 10. For long summations, summing smallest-to-largest, or using compensated (Kahan) summation, keeps the error far smaller.

## Key Takeaways

- `float`/`double` are binary approximations; 0.1 + 0.2 != 0.3 exactly.
- Compare with a magnitude-scaled tolerance, never with `==` on computed values.
- Doubles hold integers exactly only up to 2^53; precision is about 15–17 decimal digits.
- Use `decimal` for money and exact base-10 arithmetic, `double` for measurements.
