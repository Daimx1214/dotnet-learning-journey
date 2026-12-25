# ROC Curve and AUC

Many classifiers do not output a hard label but a score or probability, and
someone must choose the threshold that turns scores into decisions. The ROC
(receiver operating characteristic) curve shows what happens at every
possible threshold: for each one, it plots the true positive rate (recall)
against the false positive rate. The area under that curve, AUC, compresses
the whole picture into one number between 0 and 1 that measures how well the
model ranks positives above negatives, independent of any single threshold.

## How It Works

Sort the examples by score. Start with a threshold above every score: nothing
is predicted positive, so TPR = 0 and FPR = 0, the bottom-left corner. Lower
the threshold step by step; each time it passes a positive example, TPR jumps
up by 1 / (number of positives), and each time it passes a negative, FPR
moves right by 1 / (number of negatives). Ending below every score gives
TPR = FPR = 1, the top-right corner. A perfect model jumps straight to
TPR = 1 while FPR is still 0, giving AUC = 1. A useless random model follows
the diagonal, AUC = 0.5. AUC has a clean probabilistic meaning: it equals the
probability that a randomly chosen positive example scores higher than a
randomly chosen negative one, with ties counting as half. That makes it easy
to compute exactly by counting pairs, which is how the worked example below
does it.

## Worked Example

Take three positives with scores 0.9, 0.7, 0.4 and three negatives with
scores 0.6, 0.3, 0.2. There are 3 * 3 = 9 positive-negative pairs. The 0.9
positive beats all three negatives, the 0.7 positive also beats all three,
and the 0.4 positive beats 0.3 and 0.2 but loses to 0.6, so 2 wins. Total
wins = 3 + 3 + 2 = 8, and AUC = 8 / 9 ≈ 0.889. Now look at thresholds. At
threshold 0.65, the positives 0.9 and 0.7 are caught and no negative passes,
so TPR = 2/3 ≈ 0.667 and FPR = 0/3 = 0: a point on the left edge of the
plot. At threshold 0.35, all three positives are caught (TPR = 1) but the
0.6 negative also passes, so FPR = 1/3 ≈ 0.333. Choosing between those
operating points is a cost decision: is catching the last positive worth
accepting one false alarm in three negatives? The curve shows the menu; it
does not pick for you.

```csharp
// AUC by pair counting: P(random positive scores above random negative),
// ties count as half a win.
static double Auc(double[] positiveScores, double[] negativeScores)
{
    double wins = 0;
    foreach (double p in positiveScores)
        foreach (double n in negativeScores)
            wins += p > n ? 1.0 : p == n ? 0.5 : 0.0;
    return wins / (positiveScores.Length * negativeScores.Length);
}

// Auc(new[]{0.9,0.7,0.4}, new[]{0.6,0.3,0.2}) == 8.0/9.0 ≈ 0.889
```

## Complexity and Pitfalls

Pair counting is O(P * N), fine for small sets; the efficient method sorts
all scores once, O(n log n), and uses ranks, which is what libraries do. The
big pitfall is class imbalance: with very few positives, FPR moves in tiny
steps because negatives are plentiful, so a model can have a handsome AUC
while its precision at any usable threshold is terrible. For rare-event
problems, the precision-recall curve is often more informative. AUC also says
nothing about calibration: multiplying all scores by a constant or applying
any monotone transform leaves AUC unchanged, even if the probabilities become
meaningless. And a high AUC does not guarantee a good threshold exists for
your costs; always inspect the curve near the FPR you can actually tolerate.

## Key Takeaways

- The ROC curve plots TPR against FPR over all thresholds; AUC is the area
  under it, from 0.5 (random) to 1.0 (perfect ranking).
- AUC equals the probability that a random positive outscores a random
  negative; the example gives 8 wins in 9 pairs, AUC ≈ 0.889.
- Threshold 0.65 gave TPR ≈ 0.667 at FPR = 0, while 0.35 gave TPR = 1 at
  FPR ≈ 0.333; picking the point is a cost decision.
- Under heavy imbalance prefer precision-recall analysis, and remember AUC
  ignores calibration and threshold choice.
