# Walsh-Hadamard Transform

The Walsh-Hadamard transform (WHT) decomposes a signal into square-wave-like
basis functions with entries +1 and -1, instead of the sinusoids of the
Fourier transform. Because the transform matrix contains only additions and
subtractions, the fast Walsh-Hadamard transform (FWHT) needs no
multiplications at all, which makes it attractive for error-correcting codes,
compressed sensing, image compression, and fast randomized algorithms such as
the randomized Hadamard transform used to precondition least-squares problems.

## How It Works

The Hadamard matrices are built recursively: H1 = [1], and
H_{2n} = [[H_n, H_n], [H_n, -H_n]]. The transform of a vector x of length
n = 2^k is H_n x (often scaled by 1/n or 1/sqrt(n)). The FWHT mirrors the FFT
butterfly: for block sizes h = 1, 2, 4, ..., pair up entries distance h apart
and replace (u, v) with (u + v, u - v). After k stages every output is a
signed sum of all inputs. The transform is its own inverse up to scale:
applying it twice returns n times the original vector.

## Worked Example

Transform x = (1, 2, 3, 4) with H4 (unnormalized):

- Stage h = 1: pairs (1,2) -> (3, -1) and (3,4) -> (7, -1),
  giving (3, -1, 7, -1).
- Stage h = 2: pairs (3,7) -> (10, -4) and (-1,-1) -> (-2, 0),
  giving (10, -2, -4, 0).

So H4 x = (10, -2, -4, 0). Sanity checks: the first component is the sum
1+2+3+4 = 10, as the first row of H4 is all +1. Applying the transform again
to (10, -2, -4, 0) should give 4x = (4, 8, 12, 16), and indeed stage h = 1
gives (8, 12, -4, -4) and stage h = 2 gives (4, 8, 12, 16). With the 1/n
normalization the transform is (2.5, -0.5, -1, 0).

```csharp
static void Fwht(double[] a) // in place, length must be a power of two
{
    int n = a.Length;
    for (int h = 1; h < n; h *= 2)
    {
        for (int i = 0; i < n; i += 2 * h)
        {
            for (int j = i; j < i + h; j++)
            {
                double u = a[j], v = a[j + h];
                a[j] = u + v;
                a[j + h] = u - v;
            }
        }
    }
}

// Fwht on {1, 2, 3, 4} leaves {10, -2, -4, 0}.
```

## Complexity and Pitfalls

The FWHT runs in O(n log n) additions/subtractions and O(1) extra space,
versus O(n^2) for the naive matrix product. Values can grow by a factor of n,
so fixed-point implementations must scale between stages to avoid overflow.
The length must be a power of two; other sizes need padding, which changes
the meaning of the coefficients. Ordering is a classic trap: the recursive
(Hadamard) ordering produced above differs from sequency (Walsh) ordering,
which sorts basis functions by number of sign changes, so libraries must
document which one they return. Finally, the WHT measures correlation with
square waves, not frequencies, so it does not replace the FFT for spectral
analysis of smooth signals.

## Key Takeaways

- Hadamard matrices are built recursively from +1/-1 blocks; the transform
  uses only additions and subtractions.
- The butterfly FWHT is O(n log n) in place; (1,2,3,4) maps to (10,-2,-4,0).
- Applying it twice returns n times the input, so inversion is free.
- Watch value growth, power-of-two length, and Hadamard vs sequency ordering.
