# Berlekamp-Massey Algorithm

The Berlekamp-Massey algorithm finds the shortest linear recurrence that generates a given sequence over a finite field. Give it the first terms of a sequence (computed modulo a prime, as in competitive programming), and it returns the minimal recurrence `s[n] = c1*s[n-1] + c2*s[n-2] + ... + cL*s[n-L]`. Combined with a linear-recurrence exponentiation method such as Kitamasa, it lets you compute the n-th term for huge n after generating only the first `2L` terms by brute force.

## The Idea

The algorithm walks the sequence left to right, maintaining a candidate recurrence (the connection polynomial `C`) that explains every term seen so far. For each new term it computes the **discrepancy**: the difference between the actual term and what the current recurrence predicts. If the discrepancy is zero, the recurrence still works and nothing changes. If it is non-zero, the recurrence is corrected by adding a scaled, shifted copy of the previous recurrence `B` — the one from the last time the length `L` increased — chosen so the new term is predicted exactly while earlier terms stay correct.

All arithmetic is done modulo a prime `p`, using modular inverses for division, which is why the field must be finite (the classic algorithm works over any field; mod-prime is the common case).

## Implementation Sketch

```python
def berlekamp_massey(s, mod):
    C = [1]      # connection polynomial, C[0] = 1
    B = [1]      # previous C at last length change
    L = 0        # current recurrence length
    m = 1        # steps since B was recorded
    b = 1        # discrepancy at that time
    for n in range(len(s)):
        # discrepancy: actual vs predicted
        d = s[n] % mod
        for i in range(1, L + 1):
            d = (d + C[i] * s[n - i]) % mod
        if d == 0:
            m += 1
            continue
        T = C[:]
        coef = d * pow(b, mod - 2, mod) % mod
        if len(C) < len(B) + m:
            C += [0] * (len(B) + m - len(C))
        for i in range(len(B)):
            C[i + m] = (C[i + m] - coef * B[i]) % mod
        if 2 * L <= n:
            L = n + 1 - L
            B, b, m = T, d, 1
        else:
            m += 1
    # recurrence coefficients: s[n] = sum(rec[i] * s[n-1-i])
    rec = [(-C[i]) % mod for i in range(1, L + 1)]
    return rec
```

The running time is O(n^2) for n terms, dominated by the discrepancy computation and polynomial updates.

## Worked Example

Take the Fibonacci-like sequence `1, 1, 2, 3, 5, 8, 13, 21` over the field mod `1,000,000,007`. Running the implementation above returns:

```
rec = [1, 1]
```

That is, `L = 2` and `s[n] = 1*s[n-1] + 1*s[n-2]`, exactly the Fibonacci recurrence — recovered from the terms alone, with no prior knowledge. As a sanity check on a second sequence, `1, 1, 5, 13, 41, 121` returns `rec = [2, 3]`, i.e. `s[n] = 2*s[n-1] + 3*s[n-2]`, which indeed generates it: `2*1 + 3*1 = 5`, `2*5 + 3*1 = 13`, `2*13 + 3*5 = 41`.

## Using It with Kitamasa / Linear Recurrences

The standard pipeline for "compute the n-th term, n up to 10^18" problems where the recurrence is unknown but terms are cheap to generate (for example from a linear DP or linear automaton):

1. Generate the first `2L` terms by brute force (in practice, generate a few hundred terms; if the true order is L, 2L terms determine it uniquely).
2. Run Berlekamp-Massey to recover the recurrence of order L.
3. Use Kitamasa (or linear recurrences with exponentiation, "linear recurrences using exponentiation" / linear rec exponentiation via characteristic polynomial) to compute the n-th term in O(L^2 log n).

This turns an apparently exponential or huge-n problem into a small one, provided the underlying process really is linear over the field.

## Pitfalls

- Too few terms: with fewer than `2L` terms the recovered recurrence may be a shorter one that fits the prefix but diverges later. Generate generously many terms and, if possible, verify the recurrence predicts a few extra held-out terms.
- The sequence must genuinely satisfy a linear recurrence over the field; for non-linear sequences the algorithm still returns something, but it will not generalise.
- Sign conventions vary between implementations (some return the connection polynomial directly). Check whether your version returns `C` or the negated coefficients before feeding it to Kitamasa.
- Everything is modulo the prime, including the input terms; reduce them first.

## Key Takeaways

- Berlekamp-Massey recovers the shortest linear recurrence for a sequence over a finite field in O(n^2).
- It maintains a candidate recurrence and fixes it whenever the discrepancy on a new term is non-zero.
- For `1, 1, 2, 3, 5, 8, 13, 21` mod 1,000,000,007 it returns `[1, 1]`: `s[n] = s[n-1] + s[n-2]`.
- Pair it with Kitamasa to compute far-out terms once the recurrence is known; feed it at least `2L` terms.
