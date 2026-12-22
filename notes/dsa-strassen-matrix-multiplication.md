# Strassen's Algorithm: Faster Matrix Multiplication

Multiplying two n x n matrices the schoolbook way takes n^3 scalar multiplications: every entry of
the result is a dot product of length n. In 1969 Volker Strassen showed this is not optimal. His
algorithm splits each matrix into four blocks and combines them with seven recursive
multiplications instead of eight, trading multiplications for extra additions and dropping the
exponent from 3 to about 2.807.

## The block view

Write both matrices as 2 x 2 grids of blocks, each block an (n/2) x (n/2) matrix:

```text
A = [ A11 A12 ]      B = [ B11 B12 ]
    [ A21 A22 ]          [ B21 B22 ]
```

The naive block product needs eight block multiplications:

```text
C11 = A11*B11 + A12*B21     C12 = A11*B12 + A12*B22
C21 = A21*B11 + A22*B21     C22 = A21*B12 + A22*B22
```

Strassen instead forms seven products of sums and differences of blocks:

```text
M1 = (A11 + A22) * (B11 + B22)    M5 = (A11 + A12) * B22
M2 = (A21 + A22) * B11            M6 = (A21 - A11) * (B11 + B12)
M3 = A11 * (B12 - B22)            M7 = (A12 - A22) * (B21 + B22)
M4 = A22 * (B21 - B11)
```

and recombines them with additions only:

```text
C11 = M1 + M4 - M5 + M7    C12 = M3 + M5
C21 = M2 + M4              C22 = M1 - M2 + M3 + M6
```

The identities look like magic, but each one is just careful bookkeeping: expand the products and
the unwanted cross terms cancel, because matrix addition commutes even though matrix
multiplication does not. The order of factors in every product above matters and must not be
swapped.

## Worked example: 2 x 2 matrices

Take A = [[1, 2], [3, 4]] and B = [[5, 6], [7, 8]], so each block is one number.

```text
M1 = (1 + 4) * (5 + 8) = 5 * 13  =  65
M2 = (3 + 4) * 5       = 7 * 5   =  35
M3 = 1 * (6 - 8)       = 1 * -2  =  -2
M4 = 4 * (7 - 5)       = 4 * 2   =   8
M5 = (1 + 2) * 8       = 3 * 8   =  24
M6 = (3 - 1) * (5 + 6) = 2 * 11  =  22
M7 = (2 - 4) * (7 + 8) = -2 * 15 = -30
```

Recombining:

```text
C11 = 65 + 8 - 24 - 30 = 19
C12 = -2 + 24          = 22
C21 = 35 + 8           = 43
C22 = 65 - 35 - 2 + 22 = 50
```

So A * B = [[19, 22], [43, 50]], which matches the naive computation (1*5 + 2*7 = 19, 1*6 + 2*8 =
22, 3*5 + 4*7 = 43, 3*6 + 4*8 = 50) using seven multiplications instead of eight, at the cost of
eighteen additions.

## C# sketch

For scalar blocks the seven products are direct; for real matrices each `*` becomes a recursive
call and each `+` a block addition. Padding to a power of two (or peeling off the last row and
column) handles odd sizes.

```csharp
static long[,] Multiply2x2(long[,] a, long[,] b)
{
    long m1 = (a[0, 0] + a[1, 1]) * (b[0, 0] + b[1, 1]);
    long m2 = (a[1, 0] + a[1, 1]) * b[0, 0];
    long m3 = a[0, 0] * (b[0, 1] - b[1, 1]);
    long m4 = a[1, 1] * (b[1, 0] - b[0, 0]);
    long m5 = (a[0, 0] + a[0, 1]) * b[1, 1];
    long m6 = (a[1, 0] - a[0, 0]) * (b[0, 0] + b[0, 1]);
    long m7 = (a[0, 1] - a[1, 1]) * (b[1, 0] + b[1, 1]);

    return new long[,]
    {
        { m1 + m4 - m5 + m7, m3 + m5 },
        { m2 + m4,           m1 - m2 + m3 + m6 }
    };
}
// Multiply2x2([[1,2],[3,4]], [[5,6],[7,8]]) == [[19,22],[43,50]]
```

## Complexity and when it pays off

The recurrence T(n) = 7*T(n/2) + O(n^2) solves to O(n^log2(7)) ≈ O(n^2.807). Later algorithms
(around O(n^2.37)) are faster in theory but impractical; Strassen is the one that ships in real
libraries. Even so, constant factors are unfriendly: many temporaries, worse cache behaviour, and
weaker numerical stability from all the additions and subtractions. Implementations therefore use
Strassen only above a threshold (often n in the hundreds), with a tuned naive kernel below it. For
small or sparse matrices, the plain triple loop is usually the right choice.

## Key Takeaways

- Strassen multiplies 2 x 2 blocks with 7 recursive products instead of 8.
- The saving compounds: O(n^2.807) instead of O(n^3).
- Factor order must be preserved; only addition commutes.
- Extra additions, temporaries, and weaker stability mean it wins only for
  large, dense matrices, above a size threshold.
