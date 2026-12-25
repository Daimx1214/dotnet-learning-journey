# Discrete Fourier Transform

The Discrete Fourier Transform (DFT) rewrites a finite sequence of samples as
a sum of sinusoids. Given N samples x[0..N-1], it produces N complex numbers
X[0..N-1], where X[k] says how much of the frequency that completes k cycles
over the window is present, and at what phase. It is the bridge between the
time domain and the frequency domain: audio equalizers, image compression,
spectrum analysers, and fast polynomial multiplication all rest on it. The
inverse transform reconstructs the samples exactly, so no information is lost.

## How It Works

Each output is a dot product with a complex exponential:
X[k] = Σ x[n] · e^(-2πi·k·n/N), summed over n = 0..N-1. The factor
e^(-2πi·k·n/N) is a point rotating around the unit circle; multiplying and
summing measures how well the signal aligns with that rotation. If the signal
contains that frequency, the terms add constructively and |X[k]| is large; if
not, they cancel. X[0] is special: the exponential is 1, so X[0] is just the
sum of the samples, i.e. N times the mean, often called the DC component. For
real-valued input the spectrum is conjugate-symmetric, X[N-k] = conj(X[k]),
so the second half mirrors the first. The Fast Fourier Transform (FFT) computes
exactly the same values in O(N log N) instead of O(N²) by splitting even and
odd indices recursively.

## Worked Example

Take x = [1, 0, -1, 0], one full cosine cycle sampled at N = 4 points.
X[0] = 1 + 0 - 1 + 0 = 0: no DC offset. For k = 1 the exponentials at
n = 0, 1, 2, 3 are 1, -i, -1, i, so X[1] = 1·1 + 0·(-i) + (-1)·(-1) + 0·i
= 2. For k = 2 the exponentials are 1, -1, 1, -1, giving
X[2] = 1 + 0 - 1 + 0 = 0: no component at two cycles per window. For k = 3,
the mirror of k = 1, X[3] = 2 as well (the conjugate of X[1], which is real
here). The magnitudes are [0, 2, 0, 2]: all the energy sits at frequency
1 cycle per window, exactly as expected for a pure cosine. As a sanity check,
a constant signal [1, 1, 1, 1] gives X = [4, 0, 0, 0], pure DC.

```csharp
using System.Numerics;

// Naive O(N^2) DFT; use an FFT library for large N.
static Complex[] Dft(double[] x)
{
    int n = x.Length;
    var result = new Complex[n];
    for (int k = 0; k < n; k++)
    {
        Complex sum = Complex.Zero;
        for (int t = 0; t < n; t++)
        {
            double angle = -2.0 * Math.PI * k * t / n;
            sum += x[t] * new Complex(Math.Cos(angle), Math.Sin(angle));
        }
        result[k] = sum;
    }
    return result;
}
```

## Complexity and Pitfalls

The naive DFT is O(N²) time and O(N) extra space; the FFT brings it to
O(N log N), which is why nobody runs the naive version beyond tiny inputs.
Pitfalls: the DFT assumes the window repeats forever, so a signal that does
not complete whole cycles inside the window leaks energy into neighbouring
bins (spectral leakage); windowing functions reduce this. Frequencies above
half the sampling rate alias onto lower ones, so sample fast enough. Also,
magnitudes scale with N, so divide by N (or N/2 for a single-sided spectrum)
before comparing spectra of different lengths.

## Key Takeaways

- The DFT expresses N samples as N sinusoid components; |X[k]| is the
  strength of the frequency with k cycles per window.
- For x = [1, 0, -1, 0], X = [0, 2, 0, 2]: all energy at k = 1, none at DC.
- Real input gives a conjugate-symmetric spectrum, so half the bins suffice.
- Use the FFT for speed, watch for spectral leakage and aliasing, and
  normalize by N when comparing magnitudes.
