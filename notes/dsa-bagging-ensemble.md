# Bagging (Bootstrap Aggregating)

Bagging is an ensemble method that trains many copies of the same model on
different resampled versions of the training data and then averages their
predictions (or takes a majority vote for classification). It works best with
unstable, high-variance models such as deep decision trees: a single deep
tree changes a lot when the data changes slightly, but the average of many
such trees is much steadier. Random forests are bagging plus one extra trick,
random feature subsets at each split, which decorrelates the trees further.

## How It Works

Each of the B models is trained on a bootstrap sample: n examples drawn with
replacement from the n training examples. Because of replacement, some
examples appear two or three times and others are left out entirely; the
left-out ones are called out-of-bag (OOB) examples and give a free validation
estimate for each model. For regression the ensemble prediction is the mean
of the B predictions; for classification it is the majority vote or the mean
of predicted probabilities. The variance math explains why this helps. If
each model has variance sigma^2 and pairs of models have correlation rho, the
variance of the average is rho * sigma^2 + (1 - rho) * sigma^2 / B. Adding
more models shrinks the second term toward zero, but the first term remains,
which is why reducing correlation between models (random features, different
algorithms) matters as much as adding models.

## Worked Example

With n = 10 training examples, the probability that a given example is never
picked in one bootstrap sample is (1 - 1/10)^10 = 0.9^10 ≈ 0.349. So each
bootstrap sample contains only about 10 * (1 - 0.349) ≈ 6.51 distinct
examples, and roughly 3.49 examples are out-of-bag for that model. Now the
variance effect: suppose each tree's predictions have variance sigma^2 = 9
(standard deviation 3) and the pairwise correlation is rho = 0.3. Averaging
B = 25 trees gives variance 0.3 * 9 + 0.7 * 9 / 25 = 2.7 + 0.252 = 2.952, a
standard deviation of about 1.72 instead of 3. Even infinitely many trees
could only reach variance 2.7, because of the correlation floor. For
classification, if 5 independent models are each right with probability 0.6,
the majority is right with probability
C(5,3)*0.6^3*0.4^2 + C(5,4)*0.6^4*0.4 + 0.6^5 ≈ 0.683, a solid gain over
0.6 from voting alone.

```csharp
// Bagging: train one model per bootstrap sample, average predictions.
static double BaggedPredict(double[][] x, double[] y, double[] query,
                            int models, Random rng,
                            Func<double[][], double[], double[], double> trainAndPredict)
{
    int n = y.Length;
    double total = 0;
    for (int b = 0; b < models; b++)
    {
        var sampleX = new double[n][];
        var sampleY = new double[n];
        for (int i = 0; i < n; i++)
        {
            int idx = rng.Next(n);          // draw with replacement
            sampleX[i] = x[idx];
            sampleY[i] = y[idx];
        }
        total += trainAndPredict(sampleX, sampleY, query);
    }
    return total / models;
}
```

## Complexity and Pitfalls

Bagging multiplies training cost by B, but the models are independent, so it
parallelizes perfectly across cores, unlike boosting. Prediction also costs
B times a single model, which matters for latency-sensitive serving. Bagging
reduces variance but does not reduce bias: bagging a weak, underfitting model
like a depth-1 stump or plain linear regression gains almost nothing, because
those models are already stable. It also does not fix a systematically wrong
feature set or leaked target. Finally, the OOB estimate is slightly
pessimistic because each model sees only about 63.2% distinct examples, so
do not compare it directly with a model trained on all the data.

## Key Takeaways

- Bagging trains B models on bootstrap samples (drawn with replacement) and
  averages them, cutting variance without changing bias much.
- A bootstrap sample of size n holds about 63.2% distinct examples; with
  n = 10 that is ≈ 6.51 distinct and ≈ 3.49 out-of-bag.
- Ensemble variance is rho*sigma^2 + (1-rho)*sigma^2/B; in the example
  sigma^2 = 9, rho = 0.3, B = 25 gave variance 2.952 (sd ≈ 1.72 vs 3).
- It shines with unstable models like deep trees, parallelizes easily, and
  gains little from already-stable models.
