# Ternary Search: Finding the Peak of a Unimodal Function

Binary search needs a sorted array; ternary search is its cousin for a different shape of problem
— finding the maximum (or minimum) of a unimodal function, one that rises steadily to a single
peak and then falls steadily. There is no array and nothing to sort: the function might be a
physics simulation, a profit curve over price, or the distance to a moving target. Each iteration
evaluates the function at two interior points and discards the third of the interval that cannot
contain the peak.

## How the discard works

Given an interval [lo, hi], place two probes at the one-third and two-thirds marks: m1 = lo + (hi
- lo) / 3 and m2 = hi - (hi - lo) / 3. Compare f(m1) and f(m2) when hunting a maximum:

- If f(m1) < f(m2), the peak cannot lie in [lo, m1]: the function is still
  climbing at m1 relative to m2, so set lo = m1.
- If f(m1) > f(m2), symmetrically the peak cannot lie in [m2, hi], so hi = m2.
- If they are equal, the peak lies between them; either discard is safe.

Each iteration shrinks the interval to two-thirds of its previous width, so after k iterations the
width is (2/3)^k of the original. Stop when the interval is narrower than the precision you need,
or after a fixed iteration count (100 iterations is a common choice; (2/3)^100 is far below double
precision concerns for typical ranges). For a minimum, flip the comparison.

## Worked example

Maximise f(x) = -(x - 2)^2 + 9 on [0, 5]. The true peak is at x = 2 with f = 9.

```text
Iter 1: m1 = 1.667, f = 8.889;  m2 = 3.333, f = 7.222
        f(m1) > f(m2), so hi = 3.333.        Interval [0, 3.333], width 3.333
Iter 2: m1 = 1.111, f = 8.210;  m2 = 2.222, f = 8.951
        f(m1) < f(m2), so lo = 1.111.        Interval [1.111, 3.333], width 2.222
Iter 3: m1 = 1.852, f = 8.978;  m2 = 2.593, f = 8.649
        f(m1) > f(m2), so hi = 2.593.        Interval [1.111, 2.593], width 1.481
```

Three iterations cut the width from 5 to about 1.481 — exactly 5 * (2/3)^3 ≈ 1.481 — and the
interval already brackets the true peak x = 2. A few dozen more iterations pin it down to any
practical precision.

## C# sketch

```csharp
static double TernaryMax(Func<double, double> f, double lo, double hi, int iterations = 100)
{
    for (int i = 0; i < iterations; i++)
    {
        double m1 = lo + (hi - lo) / 3.0;
        double m2 = hi - (hi - lo) / 3.0;
        if (f(m1) < f(m2))
            lo = m1;   // peak is to the right of m1
        else
            hi = m2;   // peak is to the left of m2
    }
    return (lo + hi) / 2.0;
}

// TernaryMax(x => -(x - 2) * (x - 2) + 9, 0, 5) returns approximately 2.0.
```

The integer version searches a discrete unimodal array or function over integers: probe at the
thirds, discard, and finish with a short linear scan once the interval is tiny (say, width <= 3),
because integer thirds stop shrinking cleanly.
That final scan matters: with integers, m1 and m2 can coincide or sit adjacent to
the ends, and discarding on a comparison between equal neighbours can throw away
the peak itself if the bounds are handled carelessly.

## Complexity, comparisons, and pitfalls

Each iteration costs two function evaluations and multiplies the width by 2/3, so reaching
precision eps from width w takes O(log(w / eps)) iterations. That is slower per evaluation than
golden-section search, which reuses one probe each iteration and shrinks by about 0.618 with a
single new evaluation — worth knowing when f is expensive. If the derivative is available and
monotonic, binary search on the derivative converges faster still.

The hard requirement is unimodality. On a function with several peaks, ternary search silently
converges to whichever peak its discards happen to keep, and the answer looks just as confident as
a correct one. Flat regions are a softer trap: equal probe values on a plateau can discard the
side containing the true peak if the plateau is not actually at the top. Finally, stopping on `hi
- lo < eps` with an eps smaller than floating-point spacing near lo and hi loops forever; a fixed
iteration cap avoids that.

## Key Takeaways

- Ternary search maximises a unimodal function by discarding one third of the
  interval per iteration, using two probes.
- Width shrinks by 2/3 each step: O(log(w / eps)) iterations.
- It needs a single peak; multiple peaks give a silently wrong answer.
- Golden-section search is the cheaper-per-evaluation refinement; binary search
  on the derivative beats both when a derivative exists.
