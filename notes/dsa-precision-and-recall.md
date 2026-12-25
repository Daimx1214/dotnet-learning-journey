# Precision and Recall

Precision and recall are the two questions that matter most when a classifier
flags rare but important cases, such as fraud, spam, or disease. Precision
asks: of everything the model flagged, how much was truly positive? Recall
asks: of everything that was truly positive, how much did the model flag?
They pull in opposite directions. Flagging more aggressively catches more
real cases (recall up) but also sweeps in more false alarms (precision
down). Understanding that trade-off, and choosing where to sit on it based on
real costs, is most of applied classification work.

## How It Works

With TP true positives, FP false positives, and FN false negatives,
precision = TP / (TP + FP) and recall = TP / (TP + FN). Notice what is
absent: true negatives appear in neither formula, which is exactly why these
metrics stay informative when negatives vastly outnumber positives and
accuracy becomes meaningless. As the decision threshold lowers, the model
flags more examples, so recall rises monotonically toward 1 while precision
generally falls. Plotting precision against recall over all thresholds gives
the precision-recall curve, and its area (average precision) summarizes
ranking quality for the positive class. When a single number is needed, the
F1 score is the harmonic mean, 2 * precision * recall / (precision +
recall), which punishes a model that is lopsided: precision 1.0 with recall
0.1 gives F1 ≈ 0.18, not the flattering 0.55 an arithmetic mean would give.
The F-beta variant weights recall beta times as heavily as precision when
missing a case costs more than a false alarm.

## Worked Example

A fraud model screens 1,000 transactions, of which 50 are truly fraudulent
(5% prevalence). At the chosen threshold it produces TP = 45, FP = 15,
FN = 5, TN = 935. Precision is 45 / (45 + 15) = 45 / 60 = 0.75: three of
every four alerts are real fraud, so an analyst reviewing alerts wastes one
review in four. Recall is 45 / (45 + 5) = 0.90: the model catches 90% of the
fraud and lets 5 cases through. The F1 score is
2 * 45 / (2 * 45 + 15 + 5) = 90 / 110 ≈ 0.818. Accuracy, by contrast, is
(45 + 935) / 1000 = 0.98, which sounds excellent but hides everything: a
model that flags nothing at all would score 950 / 1000 = 0.95 accuracy with
recall exactly 0. If each missed fraud costs far more than reviewing a false
alarm, lower the threshold to push recall toward 0.98 and accept precision
dropping, say, to 0.5; if analyst time is the bottleneck, raise it instead.

```csharp
// Precision, recall, and F1 from confusion counts.
static (double Precision, double Recall, double F1) Scores(int tp, int fp, int fn)
{
    double precision = tp + fp == 0 ? 0 : (double)tp / (tp + fp);
    double recall = tp + fn == 0 ? 0 : (double)tp / (tp + fn);
    double f1 = precision + recall == 0
        ? 0
        : 2 * precision * recall / (precision + recall);
    return (precision, recall, f1);
}

// Scores(45, 15, 5) => precision 0.75, recall 0.90, F1 ≈ 0.818
```

## Complexity and Pitfalls

Computing the metrics is O(n); the pitfalls are about interpretation and
incentives. Precision depends on prevalence: the same model moved to a
population where fraud is 0.1% instead of 5% will see precision collapse,
because false positives from the huge negative pool overwhelm the few true
positives, even though recall is unchanged. Reporting precision without the
base rate is therefore misleading. Optimizing F1 blindly is another trap: F1
treats precision and recall as equally important, which is rarely true in
money terms, so weight the metric by actual costs. Small positive counts
make both metrics jumpy, and a threshold tuned on the test set overfits it;
tune on validation data instead. Finally, precision at a single threshold
says nothing about ranking quality overall; pair it with the PR curve.

## Key Takeaways

- Precision = TP / (TP + FP) measures alert quality; recall = TP / (TP + FN)
  measures coverage of real positives; true negatives enter neither.
- In the example, TP=45, FP=15, FN=5 gives precision 0.75, recall 0.90,
  F1 ≈ 0.818, while accuracy 0.98 hides a do-nothing baseline of 0.95.
- Lowering the threshold trades precision for recall; the right balance
  comes from the relative cost of false alarms versus missed cases.
- Precision collapses when prevalence drops, so always report it with the
  base rate and tune thresholds on validation data.
