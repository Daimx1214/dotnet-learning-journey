# ARIMA Time Series Forecasting

ARIMA (AutoRegressive Integrated Moving Average) is the classic statistical model for forecasting a single time series from its own past. It combines three ideas: autoregression on past values, differencing to remove trend, and a moving average over past forecast errors. Despite its age, a well-fitted ARIMA is a hard baseline to beat on short, regular series such as daily sales or monthly demand.

## How It Works

- The order (p, d, q) names the model: p autoregressive lags, d rounds of differencing, q moving-average lags.
- Differencing replaces y_t with y_t - y_{t-1}; repeating it removes trend and makes the series closer to stationary (stable mean and variance).
- The AR(p) part predicts the current value as a weighted sum of the previous p values plus a constant.
- The MA(q) part predicts using the previous q forecast errors, capturing short-lived shocks that echo for a few periods.
- Choose d by stationarity tests (ADF, KPSS) and p, q by inspecting ACF/PACF plots or by minimizing an information criterion such as AIC.
- Estimate coefficients by maximum likelihood, then check residuals: they should look like white noise with no remaining autocorrelation.
- Forecast by iterating the model forward, feeding predictions back in as lags; prediction intervals widen with horizon because errors accumulate.
- SARIMA adds seasonal orders (P, D, Q) with period m for weekly or yearly patterns.

## Worked Example

Take the series y = [100, 103, 102, 106, 110]. First differences are [3, -1, 4, 4], which look more stable than the rising levels. Fit an ARIMA(1,1,0) on the differences: d_t = 0.5 + 0.6 * d_{t-1}. The last difference is 4, so the next difference is forecast as 0.5 + 0.6*4 = 2.9, giving a one-step level forecast of 110 + 2.9 = 112.9. One more step: next difference 0.5 + 0.6*2.9 = 2.24, so the two-step forecast is 112.9 + 2.24 = 115.14. For contrast, a pure MA(1) model y_hat = 10 + 0.4 * e_{t-1} with last error e = 2 forecasts 10 + 0.8 = 10.8, and that shock effect vanishes after one period.

## Code Sketch

```csharp
// ARIMA(1,1,0): forecast differences, then accumulate back to levels
double[] ForecastArima110(double lastLevel, double lastDiff,
                          double c, double phi, int horizon)
{
    var levels = new double[horizon];
    double level = lastLevel, diff = lastDiff;
    for (int h = 0; h < horizon; h++)
    {
        diff = c + phi * diff;   // 0.5 + 0.6*4 = 2.9, then 2.24
        level += diff;
        levels[h] = level;       // 112.9, then 115.14
    }
    return levels;
}
```

- Over-differencing (d too large) injects artificial negative autocorrelation; difference only until the series is stationary, usually d = 0, 1, or rarely 2.
- ARIMA assumes regular spacing and no missing periods; resample or impute first, and use exogenous regressors (ARIMAX) when outside drivers like price or holidays matter.

## Key Takeaways

- ARIMA(p,d,q) = autoregression + differencing for stationarity + moving average of past errors.
- Model selection runs through stationarity tests, ACF/PACF, and AIC, then residual diagnostics.
- Multi-step forecasts feed predictions back as lags, so intervals widen with horizon.
- It is a strong univariate baseline; add seasonality (SARIMA) or regressors before reaching for heavier models.
