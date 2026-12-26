# R-Squared (Coefficient of Determination)

R-squared answers a simple question about a regression model: how much better is it than just predicting the mean of the target every time? It is the most quoted regression metric, and also one of the most misread, especially when it goes negative.

## How It Works

Compare two sums of squares over the data points `y_i` with predictions `y-hat_i` and target mean `y-bar`:

```text
SSres = sum (y_i - y-hat_i)^2    residual error of the model
SStot = sum (y_i - y-bar)^2      error of the "always predict the mean" baseline
R^2   = 1 - SSres / SStot
```

- `R^2 = 1`: perfect predictions, SSres is 0.
- `R^2 = 0`: the model is exactly as good as predicting the mean.
- `R^2 < 0`: the model is **worse than predicting the mean**. This is common on test data when a model overfits or the distribution shifts; R-squared is not bounded below.
- On training data with ordinary least squares (with an intercept), R^2 lies between 0 and 1, and adding more features can never decrease it, which is why adjusted R^2 penalizes extra predictors.

## Worked Example

Take `x = [1, 2, 3, 4, 5]` and `y = [2, 4, 5, 4, 5]`. The mean of `y` is `20 / 5 = 4.0`. Least squares gives slope `0.6` and intercept `2.2`, so predictions are:

| x | y | y-hat = 2.2 + 0.6x | Residual | Residual^2 | (y - 4)^2 |
|---|---|--------------------|----------|------------|-----------|
| 1 | 2 | 2.8 | -0.8 | 0.64 | 4 |
| 2 | 4 | 3.4 | 0.6 | 0.36 | 0 |
| 3 | 5 | 4.0 | 1.0 | 1.00 | 1 |
| 4 | 4 | 4.6 | -0.6 | 0.36 | 0 |
| 5 | 5 | 5.2 | -0.2 | 0.04 | 1 |

SSres = 0.64 + 0.36 + 1.00 + 0.36 + 0.04 = 2.4. SStot = 4 + 0 + 1 + 0 + 1 = 6.0. So R^2 = 1 - 2.4 / 6.0 = 1 - 0.4 = **0.60**: the line explains 60% of the variance around the mean.

Now a bad model that always predicts 10: SSres = (2-10)^2 + (4-10)^2 + (5-10)^2 + (4-10)^2 + (5-10)^2 = 64 + 36 + 25 + 36 + 25 = 186. R^2 = 1 - 186 / 6 = 1 - 31 = **-30**. Predicting the mean (4) would give SSres = SStot = 6 and R^2 = 0, so this model is dramatically worse than the trivial baseline, and the negative score says so honestly.

```csharp
double RSquared(double[] actual, double[] predicted)
{
    double mean = actual.Average();
    double ssRes = actual.Zip(predicted, (y, yHat) => (y - yHat) * (y - yHat)).Sum();
    double ssTot = actual.Sum(y => (y - mean) * (y - mean));
    return 1.0 - ssRes / ssTot;
}

// RSquared(new[]{2.0,4,5,4,5}, new[]{2.8,3.4,4.0,4.6,5.2}) == 0.60
// RSquared(new[]{2.0,4,5,4,5}, new[]{10.0,10,10,10,10})  == -30.0
```

## When to Use

- Use R^2 to communicate fit relative to the mean baseline, and always report it on held-out data, not training data.
- Pair it with an absolute error metric such as RMSE or MAE: R^2 is scale-free, so it cannot tell you whether errors are 0.1 units or 1000 units.
- A high R^2 does not prove the model is correct, causal, or unbiased; it only measures variance explained.
- Comparing R^2 across different datasets is misleading, because SStot depends on how spread out each dataset's target is.

## Key Takeaways

- R^2 = 1 - SSres/SStot measures improvement over predicting the mean.
- The worked regression gives SSres 2.4, SStot 6.0, and R^2 = 0.60.
- R^2 can be negative on test data; predicting 10 for the same points gives R^2 = -30.
- Always pair R^2 with an absolute metric like RMSE and evaluate on held-out data.
