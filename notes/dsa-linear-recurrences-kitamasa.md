# Kitamasa Algorithm for Linear Recurrences

The Kitamasa algorithm computes the n-th term of a linear recurrence of order k in O(k^2 log n) time. For a recurrence like `s[n] = c1*s[n-1] + c2*s[n-2] + ... + ck*s[n-k]` with n as large as 10^18, it beats matrix exponentiation, which costs O(k^3 log n) because it multiplies k-by-k matrices.

## The Core Idea

Any term `s[n]` can be expressed as a linear combination of the first k terms:

```
s[n] = a0*s[0] + a1*s[1] + ... + a(k-1)*s[k-1]
```

So the problem reduces to finding the coefficient vector `a` for the given n. Kitamasa represents a coefficient vector as a polynomial of degree less than k, where multiplying two vectors corresponds to composing them, and any term of degree k or higher is reduced back using the recurrence itself: `x^k = c1*x^(k-1) + c2*x^(k-2) + ... + ck`. Binary exponentiation then builds the vector for `x^n` from the vector for `x`, in O(log n) combine steps.

## The Combine Step

Given coefficient vectors `p` and `q` (each length k), their product is first an ordinary polynomial multiplication, giving degrees up to `2k - 2`. Then reduce from the top down: for each degree `d >= k`, replace `x^d` using the recurrence shifted by `d - k`:

```
x^d = x^(d-k) * x^k = c1*x^(d-1) + c2*x^(d-2) + ... + ck*x^(d-k)
```

```python
def combine(p, q, c):
    k = len(c)
    tmp = [0] * (2 * k - 1)
    for i in range(k):
        for j in range(k):
            tmp[i + j] += p[i] * q[j]
    # reduce degrees >= k, highest first
    for d in range(2 * k - 2, k - 1, -1):
        if tmp[d] == 0:
            continue
        for i in range(1, k + 1):
            tmp[d - i] += tmp[d] * c[i - 1]
    return tmp[:k]
```

Multiplication is O(k^2) and reduction is O(k^2), so one combine is O(k^2), and binary exponentiation gives O(k^2 log n) overall. (In practice all arithmetic is done modulo a prime such as 1,000,000,007.)

## Worked Example: Fibonacci

For Fibonacci, k = 2 and `c = [1, 1]`, so the reduction rule is `x^2 = x + 1`. Coefficient vector `[a0, a1]` means `a0*s[0] + a1*s[1]`. The vector for `x` itself is `[0, 1]`, and the identity (for `x^0`) is `[1, 0]`.

- `x^2 = combine([0,1], [0,1])`: raw product is `x^2`, i.e. `tmp = [0, 0, 1]`; reducing degree 2 gives `tmp = [1, 1, 0]`, so the vector is `[1, 1]`. Check: `s[2] = s[0] + s[1]`. Correct.
- `x^3 = combine([1,1], [0,1])`: raw product `tmp = [0, 1, 1]`; reducing degree 2 adds 1 to both lower coefficients, giving `[1, 2]`. Check: `s[3] = s[0] + 2*s[1]`; with `s[0] = 0, s[1] = 1` that is 2. Correct.
- Continuing, `x^10` has coefficient vector `[34, 55]`, so `s[10] = 34*s[0] + 55*s[1] = 55`, the correct 10th Fibonacci number.

Notice the pattern: for Fibonacci the coefficient vectors are themselves pairs of consecutive Fibonacci numbers, which is exactly the identity the fast-doubling method exploits.

## Kitamasa vs Matrix Exponentiation

- **Matrix exponentiation**: O(k^3 log n) time, O(k^2) memory, but conceptually simple and easy to adapt when the state transition is not a pure scalar recurrence.
- **Kitamasa**: O(k^2 log n) time, O(k) memory, needs the recurrence in standard form. For k in the hundreds or thousands (for example a recurrence recovered by Berlekamp-Massey), this is the difference between feasible and not.

## Pitfalls

- Coefficient ordering: decide whether `c[0]` multiplies `s[n-1]` or `s[n-k]` and keep the reduction consistent with that choice; mixing conventions is the most common bug.
- Reducing from low degree to high degree breaks, because reducing a lower degree can create new high-degree terms. Always reduce highest degree first.
- For n < k, the answer is simply `s[n]`; the exponentiation machinery assumes n >= 1 and is unnecessary there.
- Negative coefficients (from Berlekamp-Massey over a field) must be normalised modulo the prime before combining.

## Key Takeaways

- Kitamasa expresses `s[n]` as a combination of the first k terms and finds the coefficients by binary exponentiation.
- Combine = polynomial multiplication plus reduction of degrees >= k using the recurrence, in O(k^2).
- Total cost O(k^2 log n), versus O(k^3 log n) for matrix exponentiation.
- For Fibonacci, `x^10` reduces to `[34, 55]`, giving `s[10] = 55`.
