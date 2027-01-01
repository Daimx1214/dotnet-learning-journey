# Semi-Supervised Self-Training with Pseudo-Labels

Self-training is a semi-supervised method that uses a model trained on a small labeled set to label unlabeled data, then retrains on the combination. Predictions the model makes with high confidence are treated as pseudo-labels, on the assumption that confident predictions are usually correct. It is simple to implement with any classifier that outputs probabilities, which is why it remains a practical baseline.

## How It Works

- Train an initial model on the labeled set L (often only a few hundred examples).
- Predict probabilities for every example in the unlabeled pool U.
- Keep predictions whose confidence clears a threshold tau, commonly 0.9 or higher, and assign them pseudo-labels.
- Add the pseudo-labeled examples to the training set and retrain, either from scratch or by fine-tuning.
- Optionally iterate: the improved model re-labels the remaining pool, and newly confident examples join the training set.
- Class balancing matters: cap how many pseudo-labels per class are added per round so a majority class does not swamp the rest.
- A held-out labeled validation set, never pseudo-labeled, decides when to stop and whether a round actually helped.

## Worked Example

Suppose L has 200 labeled examples and U has 1000 unlabeled ones. With threshold tau = 0.9, the initial model is at least 90 percent confident on 620 of the 1000 pool examples, so 620 pseudo-labels are added and the training set grows from 200 to 820 examples, a 4.10x increase. If those confident predictions are actually 92 percent precise, then about 570 of the 620 pseudo-labels are correct and about 50 are wrong. The added data therefore carries 8.0 percent label noise, and across the full 820-example training set the noise rate is 50 / 820, about 6.05 percent. That trade is usually worth it: the model gains 570 correctly labeled examples for free, at the cost of roughly 50 wrong ones, which most classifiers tolerate at this scale. Lowering tau would add more examples but at lower precision, so the noise share would climb quickly.

## Code Sketch

```csharp
// Select pseudo-labels above a confidence threshold.
static List<(double[] X, int Label)> PseudoLabel(
    List<double[]> pool, Func<double[], double[]> predict, double tau = 0.9)
{
    var accepted = new List<(double[], int)>();
    foreach (var x in pool)
    {
        double[] probs = predict(x);
        int label = Array.IndexOf(probs, probs.Max());
        if (probs[label] >= tau)
            accepted.Add((x, label));
    }
    return accepted; // 620 of 1000 in the example at tau = 0.9
}
```

- Confirmation bias is the central risk: the model reinforces its own mistakes, so pseudo-labels rarely fix systematic errors on hard subpopulations.
- Calibration matters more than raw accuracy; an overconfident model passes the threshold with wrong labels, so temperature scaling or a high tau helps.
- Modern variants (FixMatch, Mean Teacher) add consistency regularization: the pseudo-label comes from a weakly augmented view and is enforced on a strongly augmented view.

## Key Takeaways

- Self-training converts confident predictions on unlabeled data into extra training data, growing 200 labels to 820 in the example.
- The threshold tau controls the precision-versus-coverage trade-off; higher tau means fewer but cleaner pseudo-labels.
- Expect some label noise (about 6 percent overall in the example) and verify gains on a clean validation set.
- Balance classes and beware confirmation bias, the failure mode where the model just teaches itself its own errors.
