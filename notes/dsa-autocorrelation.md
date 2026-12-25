# Autocorrelation

Autocorrelation measures how similar a time series is to a delayed copy of
itself. Instead of comparing two different variables, as ordinary correlation
does, it compares the series x[t] with x[t + k] for a chosen lag k. A strong
positive value at some lag means the pattern tends to repeat after k steps,
which is how you detect seasonality: daily temperatures correlate with
yesterday, retail sales correlate with the same week last year, and a
vibrating signal correlates with itself one period later. A negative value
means peaks tend to line up with troughs at that lag.

## How It Works

First subtract the mean, giving deviations d[t] = x[t] - mean. The
autocovariance at lag k averages the products d[t] * d[t + k] over the pairs
that exist, and autocorrelation divides that by the variance, so the result
lies between -1 and 1. Lag 0 always gives exactly 1, because the series is
compared with itself. Two estimator variants exist: dividing the lag-k sum by
(n - k) uses only the available pairs, while dividing by n shrinks large lags
toward zero. Either is fine if you are consistent, but the choice changes the
numbers, so state it. Plotting autocorrelation against lag gives the
correlogram, a standard first diagnostic for time series.

## Worked Example

Take x = [2, 4, 6, 4, 2, 4, 6, 4], a wave with period 4. The mean is 4, so the
deviations are [-2, 0, 2, 0, -2, 0, 2, 0] and the variance is
(4 + 0 + 4 + 0 + 4 + 0 + 4 + 0) / 8 = 2. At lag 1 the products are all zero
(each peak or trough neighbours a zero deviation), so r(1) = 0. At lag 2 the
pairs are (-2, 2), (0, 0), (2, -2), (0, 0), (-2, 2), (0, 0): the products sum
to -12 over 6 pairs, an average of -2, so r(2) = -2 / 2 = -1. That makes
sense: shifting by half a period flips peaks into troughs. At lag 4 the pairs
are (-2, -2), (0, 0), (2, 2), (0, 0), averaging (4 + 0 + 4 + 0) / 4 = 2, so
r(4) = 1. The correlogram 1, 0, -1, 0, 1 at lags 0-4 reveals the period
immediately.

```csharp
// Autocorrelation at a given lag, dividing by the number of pairs.
static double Autocorrelation(double[] x, int lag)
{
    double mean = x.Average();
    double variance = x.Sum(v => (v - mean) * (v - mean)) / x.Length;
    if (variance == 0) return 0; // constant series: undefined, return 0

    double sum = 0;
    for (int t = 0; t + lag < x.Length; t++)
        sum += (x[t] - mean) * (x[t + lag] - mean);
    double autocovariance = sum / (x.Length - lag);
    return autocovariance / variance;
}
```

## Complexity and Pitfalls

Computing one lag costs O(n); all lags up to n cost O(n²), while the FFT route
(autocorrelation via the power spectrum) costs O(n log n) and is what
libraries use for long series. Pitfalls: a trend inflates every lag, because
early values are all below the mean and late values all above it, so detrend
or difference first. Large lags rest on few pairs and are noisy; a common rule
is to trust only lags up to about n / 4. Finally, autocorrelation shows
repetition, not causation, and white noise still produces small non-zero
values by chance, roughly within ±2/√n.

## Key Takeaways

- Autocorrelation compares a series with its own lagged copy; peaks in the
  correlogram reveal the period of a repeating pattern.
- For [2, 4, 6, 4, 2, 4, 6, 4], r(1) = 0, r(2) = -1, and r(4) = 1, exposing
  the period-4 wave.
- Lag 0 is always 1, and the estimator variant (divide by n or n - k) must be
  stated because it changes large-lag values.
- Detrend before interpreting, distrust very large lags, and use the FFT
  method for long series.
