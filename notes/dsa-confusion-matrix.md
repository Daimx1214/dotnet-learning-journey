# Confusion Matrix

A confusion matrix is the basic scorecard of a classifier. For binary
classification it is a 2x2 table counting four outcomes: true positives (TP),
false positives (FP), false negatives (FN), and true negatives (TN). Every
common classification metric, accuracy, precision, recall, specificity, F1,
is just a ratio built from these four counts. Looking at the matrix itself,
rather than a single summary number, shows exactly which kind of mistake a
model makes, which is what you need when the two mistake types have very
different costs.

## How It Works

Rows usually represent the actual class and columns the predicted class (the
transpose convention also exists, so always check the labels). From the four
counts: accuracy = (TP + TN) / total measures overall correctness. Precision
= TP / (TP + FP) asks, of everything flagged positive, how much really was
positive. Recall (sensitivity, true positive rate) = TP / (TP + FN) asks, of
all real positives, how many were caught. Specificity (true negative rate)
= TN / (TN + FP) is the same question for the negative class. The F1 score
is the harmonic mean of precision and recall, 2TP / (2TP + FP + FN), useful
when both matter and classes are imbalanced. The Matthews correlation
coefficient (MCC) uses all four cells and stays meaningful under imbalance.
For multiclass problems the matrix grows to CxC, and the diagonal holds the
correct predictions while off-diagonal cells reveal which classes get
confused with each other, often the most actionable insight of all.

## Worked Example

Suppose a disease-screening model is tested on 200 patients and produces
TP = 80, FP = 20, FN = 10, TN = 90. There are 90 actual positives and 110
actual negatives. Accuracy is (80 + 90) / 200 = 0.85. Precision is
80 / (80 + 20) = 0.80: one in five positive flags is a false alarm. Recall
is 80 / (80 + 10) ≈ 0.889: the model catches about 89% of real cases and
misses 10 patients. Specificity is 90 / (90 + 20) ≈ 0.818. The F1 score is
160 / (160 + 20 + 10) = 160 / 190 ≈ 0.842. The MCC works out to about 0.704,
a strong but not perfect correlation. The matrix also frames the decision:
if missing a case (FN) is far worse than a false alarm (FP), you would lower
the decision threshold to trade some precision for higher recall, and the
matrix at the new threshold shows exactly what that trade costs.

```csharp
// Build the four counts and the headline metrics from predictions.
static (double Accuracy, double Precision, double Recall, double F1)
    Evaluate(int[] actual, int[] predicted)
{
    int tp = 0, fp = 0, fn = 0, tn = 0;
    for (int i = 0; i < actual.Length; i++)
    {
        if (actual[i] == 1 && predicted[i] == 1) tp++;
        else if (actual[i] == 0 && predicted[i] == 1) fp++;
        else if (actual[i] == 1 && predicted[i] == 0) fn++;
        else tn++;
    }
    double accuracy = (double)(tp + tn) / actual.Length;
    double precision = tp + fp == 0 ? 0 : (double)tp / (tp + fp);
    double recall = tp + fn == 0 ? 0 : (double)tp / (tp + fn);
    double f1 = 2.0 * tp / (2 * tp + fp + fn);
    return (accuracy, precision, recall, f1);
}
```

## Complexity and Pitfalls

Building the matrix is O(n) and trivial; the pitfalls are interpretive.
Accuracy alone is misleading under class imbalance: with 1% positives, a
model that always says "negative" scores 99% accuracy while catching nothing.
Always compare against that majority-class baseline. Precision and recall
depend on the decision threshold, so a matrix is a snapshot at one threshold,
not a property of the model; threshold-free views like ROC or PR curves
complement it. Small test sets make the counts jumpy: with only 10 positives,
one extra FN swings recall by 10 points. And in multiclass settings, a high
overall accuracy can hide one class that is never predicted correctly, which
only the per-class rows reveal.

## Key Takeaways

- The confusion matrix counts TP, FP, FN, TN; every standard classification
  metric is a ratio of these four numbers.
- In the example (TP=80, FP=20, FN=10, TN=90): accuracy 0.85, precision
  0.80, recall ≈ 0.889, specificity ≈ 0.818, F1 ≈ 0.842.
- Which error matters more, FP or FN, should drive threshold choice; the
  matrix makes that trade-off explicit.
- Never trust accuracy alone under imbalance; check the majority baseline
  and per-class performance.
