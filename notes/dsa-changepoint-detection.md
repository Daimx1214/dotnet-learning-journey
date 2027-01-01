# Changepoint Detection

Changepoint detection finds moments where the statistical behavior of a time series shifts: a mean jumps, variance doubles, or a trend bends. It underpins alerting on metrics, quality control on production lines, and segmenting user behavior before and after a release. The central question is always the same: does splitting the series at this point explain the data enough better to justify the extra complexity?

## How It Works

- Model the series as segments, each with its own parameters (for example, a constant mean with Gaussian noise).
- For a candidate split point, measure fit by the sum of squared errors (SSE) within each segment, or by log-likelihood for other distributions.
- A single split that cuts SSE dramatically is evidence of a changepoint; small improvements are just noise fitting.
- Penalize each extra segment (BIC-style penalty or a fixed cost per changepoint) so the method does not shatter the series into single points.
- Exact search over all segmentations is O(n^2) with dynamic programming (optimal partitioning); PELT prunes candidates to reach near-linear time in practice.
- CUSUM is the online cousin: accumulate deviations from a target and alarm when the cumulative sum crosses a threshold, trading detection delay against false alarms.
- Binary segmentation is a greedy alternative: find the best single split, then recurse on each side.

## Worked Example

Consider eight observations: [10, 11, 9, 10, 16, 15, 17, 16]. With no split, the overall mean is 13.0 and SSE = 76. Splitting after the fourth point gives segment means 10.0 and 16.0, with within-segment SSE of only 4.0 in total, a reduction of 72. That huge drop, far beyond any reasonable per-changepoint penalty, marks a clear level shift. Running a one-sided CUSUM with target 10 and allowance k = 1 on [10, 11, 9, 16, 15, 17] gives cumulative sums 0, 0, 0, 5, 9, 15, so a threshold of h = 10 would alarm at the third post-shift point, illustrating the detection-delay tradeoff.

## Code Sketch

```csharp
double SegmentSse(double[] x, int start, int end) // [start, end)
{
    double mean = 0;
    for (int i = start; i < end; i++) mean += x[i];
    mean /= end - start;
    double sse = 0;
    for (int i = start; i < end; i++) sse += (x[i] - mean) * (x[i] - mean);
    return sse;
}

// Best single split: minimize SSE(left) + SSE(right) + penalty
// For [10,11,9,10,16,15,17,16]: no split SSE = 76,
// split after index 4 gives 4.0, a reduction of 72.
```

- Gradual drift and seasonality masquerade as changepoints under a constant-mean model; detrend or deseasonalize first, or use a cost function that allows slopes.
- The penalty choice controls sensitivity more than the algorithm does; calibrate it on historical data with known incidents before trusting alerts.

## Key Takeaways

- A changepoint is where a segmented model fits much better than a single-regime model, after penalizing complexity.
- SSE or log-likelihood gain, minus a per-segment penalty, is the core scoring rule.
- PELT and optimal partitioning handle offline segmentation; CUSUM handles online alarming with a delay/false-alarm tradeoff.
- Always sanity-check detected points against known events such as deploys, holidays, and sensor changes.
