# F1 Score: Precision, Recall, and Their Harmonic Mean

Accuracy lies when classes are imbalanced: a model that never flags fraud can be 99% accurate and completely useless. Precision and recall look at the positive class directly, and the F1 score combines them into a single number that punishes a model for sacrificing either one.

## How It Works

From the confusion matrix counts TP (true positives), FP (false positives), FN (false negatives), and TN (true negatives):

```text
Precision = TP / (TP + FP)   of everything flagged positive, how much really was
Recall    = TP / (TP + FN)   of everything really positive, how much we caught
F1        = 2 * Precision * Recall / (Precision + Recall)
          = 2*TP / (2*TP + FP + FN)
```

F1 is the **harmonic** mean of precision and recall, not the arithmetic mean. The harmonic mean is dragged toward the smaller value, so a model with precision 1.0 and recall 0.1 gets F1 of about 0.18, not 0.55. You cannot buy a good F1 by maxing one side and ignoring the other.

For multiclass problems there are two standard averages:

- **Macro F1:** compute F1 per class, then average. Every class counts equally, so rare classes matter as much as common ones.
- **Micro F1:** pool TP, FP, and FN across all classes first, then compute one F1. Frequent classes dominate. In single-label multiclass problems micro precision, micro recall, and micro F1 are all equal (and equal to accuracy), because total FP always equals total FN.

## Worked Example

A classifier produces TP = 80, FP = 20, FN = 10, TN = 90 (200 cases):

- Precision = 80 / (80 + 20) = 0.800
- Recall = 80 / (80 + 10) = 0.889
- F1 = 2 * 0.800 * 0.889 / (0.800 + 0.889) = 0.842
- Accuracy = (80 + 90) / 200 = 0.850, close here only because classes are fairly balanced.

Now a 3-class problem with per-class counts:

| Class | TP | FP | FN | Precision | Recall | F1 |
|-------|----|----|----|-----------|--------|----|
| A | 40 | 10 | 5 | 0.800 | 0.889 | 0.842 |
| B | 30 | 5 | 15 | 0.857 | 0.667 | 0.750 |
| C | 10 | 15 | 10 | 0.400 | 0.500 | 0.444 |

Macro F1 = (0.842 + 0.750 + 0.444) / 3 = 0.679. Micro pooling gives TP = 80, FP = 30, FN = 30, so micro precision = micro recall = micro F1 = 80 / 110 = 0.727. The micro score looks healthier because it hides class C, the weak rare class that macro averaging exposes.

```csharp
double F1Score(int tp, int fp, int fn)
{
    if (tp == 0) return 0.0;
    double precision = (double)tp / (tp + fp);
    double recall = (double)tp / (tp + fn);
    return 2 * precision * recall / (precision + recall);
}

// F1Score(80, 20, 10) == 0.8421 (approximately)
```

## When to Use

- Use F1 when positive cases are rare or when false positives and false negatives both matter.
- Use macro F1 when every class matters equally, for example per-language or per-category quality.
- Use micro F1 when overall volume-weighted performance is what counts.
- If one error type is clearly costlier, use the F-beta score instead: beta > 1 weights recall more, beta < 1 weights precision more. Plain F1 silently assumes both errors cost the same, which is often false.

## Key Takeaways

- Precision asks "when we say positive, are we right?"; recall asks "of the real positives, how many did we catch?"
- F1 is their harmonic mean, so it collapses if either side collapses.
- TP=80, FP=20, FN=10 gives precision 0.800, recall 0.889, F1 0.842.
- Macro averaging treats classes equally (0.679 above); micro pooling weights by volume (0.727) and can hide a failing rare class.
