# Exponential Smoothing

Exponential smoothing is a family of simple forecasting methods for time
series. The basic version, simple exponential smoothing, keeps a running
level estimate and updates it each period as a weighted blend of the newest
observation and the previous estimate. Recent observations get the most
weight, and the weight of older ones decays exponentially, which is where
the name comes from. It is a staple baseline for demand and sales
forecasting: hard to beat when the series has no strong trend or seasonality,
cheap to run, and easy to explain.

## How It Works

Let S_t be the smoothed level after seeing observation y_t, and alpha the
smoothing factor between 0 and 1. The update is
S_t = alpha * y_t + (1 - alpha) * S_{t-1}, and the forecast for the next
period is simply S_t. Unrolling the recursion shows S_t is a weighted
average of all past observations with weights alpha, alpha(1-alpha),
alpha(1-alpha)^2, ..., plus a fading contribution from the initial value.
Alpha near 1 makes the forecast chase the latest observation (responsive but
jumpy); alpha near 0 makes it very stable but slow to react to genuine level
shifts. The equivalent error-correction form,
S_t = S_{t-1} + alpha * (y_t - S_{t-1}), shows each step correcting a
fraction alpha of the last forecast error. Extensions add components: Holt's
method adds a trend term, and Holt-Winters adds seasonality, each with its
own smoothing factor. Alpha is usually chosen to minimize past one-step
forecast errors on a validation stretch.

## Worked Example

Take observations 100, 110, 105, 120 with alpha = 0.3, initializing the level
at the first observation, S = 100. After y = 110, the forecast error was
110 - 100 = 10, and the level updates to
S = 0.3 * 110 + 0.7 * 100 = 33 + 70 = 103. Next, y = 105 arrives against a
forecast of 103, an error of 2, and
S = 0.3 * 105 + 0.7 * 103 = 31.5 + 72.1 = 103.6. Then y = 120 arrives
against a forecast of 103.6, an error of 16.4, and
S = 0.3 * 120 + 0.7 * 103.6 = 36 + 72.52 = 108.52. So the forecast for the
next period is 108.52. Notice the weights: the latest observation 120
contributes with weight 0.3, the one before with 0.3 * 0.7 = 0.21, then
0.147, decaying by a factor of 0.7 each step back. A larger alpha, say 0.8,
would have pulled the level much closer to 120, which is better if the jump
is a real level shift and worse if it is a one-off spike.

```csharp
// Simple exponential smoothing: returns the next-period forecast
// after consuming the whole series.
static double ExponentialSmoothing(double[] y, double alpha)
{
    double level = y[0];
    for (int t = 1; t < y.Length; t++)
        level = alpha * y[t] + (1 - alpha) * level;
    return level;
}

// ExponentialSmoothing(new[]{100.0,110,105,120}, 0.3) == 108.52
```

## Complexity and Pitfalls

The method is O(n) time and O(1) memory, updating online as data streams in.
The pitfalls come from mismatch between method and series. Simple exponential
smoothing assumes a flat level, so on a trending series its forecasts lag
systematically behind; use Holt's trend version instead. Seasonality (weekly
or yearly patterns) needs Holt-Winters or seasonal decomposition, otherwise
the level chases the seasonal wave and is always out of phase. Outliers
contaminate the level for many periods because their weight decays slowly
when alpha is small; robust variants cap the influence of huge errors.
Initialization matters for short series, since the starting level's weight
(1 - alpha)^t fades only gradually. And alpha tuned on the same data used to
judge the forecast flatters the result; hold out the tail of the series for
honest evaluation.

## Key Takeaways

- Simple exponential smoothing updates a level estimate as
  S = alpha * y + (1 - alpha) * S, and forecasts the current level.
- Observation weights decay geometrically: alpha, alpha(1-alpha),
  alpha(1-alpha)^2, ..., so recent data dominates.
- With alpha = 0.3 on 100, 110, 105, 120, the level moved 100 -> 103 ->
  103.6 -> 108.52, which is the next-period forecast.
- Match the variant to the series: Holt for trend, Holt-Winters for
  seasonality, and tune alpha on held-out data.
