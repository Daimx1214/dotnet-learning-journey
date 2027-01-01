# Active Learning and Uncertainty Sampling

Active learning reduces labeling cost by letting the model choose which unlabeled examples a human should label next, instead of labeling at random. The intuition is that examples the model is already sure about teach it little, while examples near its decision boundary are the most informative. Uncertainty sampling is the simplest and most widely used query strategy for picking those examples.

## How It Works

- Start with a small labeled seed set and a large unlabeled pool.
- Train the current model on the labeled set and predict probabilities for every pool example.
- Score each pool example by uncertainty: least-confident (1 - max probability), margin (gap between top two classes), or entropy of the predicted distribution.
- Query the B most uncertain examples (the batch size) and send them to a human oracle for labeling.
- Add the newly labeled examples to the training set, retrain, and repeat until the labeling budget is spent or accuracy plateaus.
- Entropy, H = -sum_c p_c * log2(p_c), uses the whole distribution, so it suits multi-class problems better than margin.
- Because the model chooses its own training data, the labeled set is biased toward hard examples; evaluation must still use a separate, randomly sampled test set.

## Worked Example

For a binary classifier, entropy in bits is H(p) = -(p*log2(p) + (1-p)*log2(1-p)), where p is the predicted probability of the positive class. Four pool examples score as follows:

- p = 0.50: H = 1.0000 bits, margin = 0.00 (maximum uncertainty)
- p = 0.70: H = 0.8813 bits, margin = 0.40
- p = 0.90: H = 0.4690 bits, margin = 0.80
- p = 0.99: H = 0.0808 bits, margin = 0.98 (almost certain)

With a batch size of B = 2, uncertainty sampling queries the p = 0.50 and p = 0.70 examples first. The p = 0.99 example is left unlabeled because the model would learn almost nothing from confirming what it already believes. Note how entropy falls off non-linearly: moving from 0.50 to 0.70 barely reduces uncertainty, while 0.90 to 0.99 nearly eliminates it.

## Code Sketch

```csharp
// Binary entropy in bits; higher means more uncertain.
static double Entropy(double p)
{
    if (p <= 0.0 || p >= 1.0) return 0.0;
    return -(p * Math.Log2(p) + (1 - p) * Math.Log2(1 - p));
}

// Pick the B most uncertain pool examples to label next.
static int[] QueryBatch(double[] probs, int batchSize) =>
    probs.Select((p, i) => (i, h: Entropy(p)))
         .OrderByDescending(x => x.h)
         .Take(batchSize)
         .Select(x => x.i)
         .ToArray();
// Entropy(0.5) = 1.0, Entropy(0.7) = 0.8813, Entropy(0.99) = 0.0808
```

- Pure uncertainty sampling can pick outliers and mislabeled-looking examples the model will never get right; density weighting or clustering the pool first mitigates this.
- Batch queries risk redundancy: the top-B uncertain examples may be near-duplicates, so diversity-aware selection (e.g. core-set or cluster-then-sample) often beats naive top-B.
- Cold start matters: with a tiny or unrepresentative seed set, early uncertainty estimates are unreliable.

## Key Takeaways

- Active learning spends the labeling budget where the model is most uncertain, typically reaching a target accuracy with far fewer labels than random sampling.
- Entropy, margin, and least-confident are the standard uncertainty scores; entropy uses the full predicted distribution.
- The loop is train, score the pool, query a batch, label, retrain, and repeat within budget.
- Watch for outliers, redundant batches, and biased evaluation sets, which are the classic failure modes.
