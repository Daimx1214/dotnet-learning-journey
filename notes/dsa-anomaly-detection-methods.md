# Anomaly Detection Methods

Anomaly detection flags observations that do not fit the pattern of the rest of the data: fraudulent transactions, failing sensors, intrusions, or broken pipelines. There is no single best method, because "anomalous" depends on context, but the toolbox is well understood: robust statistics for one dimension, distance and density methods for many, and isolation or reconstruction models for complex data. The hardest part is usually not the algorithm but setting a threshold that balances missed incidents against alert fatigue.

## How It Works

- Z-score methods flag points far from the mean in standard-deviation units, but the outliers themselves inflate both statistics.
- Robust variants use the median and MAD (median absolute deviation), which resist contamination; the modified z-score is 0.6745 * (x - median) / MAD.
- IQR fences flag points below Q1 - 1.5*IQR or above Q3 + 1.5*IQR, the rule behind box plots.
- Distance-based methods (k-NN distance, LOF) score points by how isolated they are from their neighbors in feature space.
- Isolation Forest builds random trees; anomalies need fewer splits to isolate, so their average path length is short.
- Reconstruction methods (PCA, autoencoders) flag points the model cannot reproduce well, measured by reconstruction error.
- Time series need context: compare against a seasonal forecast and flag large residuals, not raw values.
- Evaluate with precision/recall on labeled incidents when available, and always inspect the top-scored points manually before automating alerts.

## Worked Example

Take response times [10, 11, 9, 10, 12, 10, 11, 30]. The mean is 12.875 and the standard deviation is about 6.53, so the plain z-score of 30 is (30 - 12.875) / 6.53 = about 2.62, noticeable but not dramatic, because the outlier dragged the mean and inflated the spread. The median is 10.5 and the MAD is 0.5, giving a modified z-score of 0.6745 * (30 - 10.5) / 0.5 = 26.31, which screams anomaly. Same data, same point: the robust statistic sees it clearly while the classical one is half-blinded by the outlier itself.

## Code Sketch

```csharp
double Median(double[] x)
{
    var s = x.OrderBy(v => v).ToArray();
    int n = s.Length;
    return n % 2 == 1 ? s[n / 2] : (s[n / 2 - 1] + s[n / 2]) / 2.0;
}

double ModifiedZ(double[] x, double value)
{
    double med = Median(x);
    double mad = Median(x.Select(v => Math.Abs(v - med)).ToArray());
    return 0.6745 * (value - med) / mad;
}
// ModifiedZ([10,11,9,10,12,10,11,30], 30) == 26.31 approx
// Common flag threshold: |modified z| > 3.5
```

- Contamination assumptions matter: methods like Isolation Forest ask what fraction of data is anomalous, and a wrong guess directly sets the false-alarm rate.
- Beware concept drift: what was anomalous last quarter may be normal after a product change, so retrain baselines and review thresholds on a schedule.

## Key Takeaways

- Robust statistics (median, MAD) detect univariate outliers far better than mean and standard deviation.
- Isolation, distance, density, and reconstruction methods cover multivariate cases with different assumptions.
- Scores are only half the system; threshold choice and alert review decide real-world value.
- For time series, detect anomalies in residuals after removing trend and seasonality.
