# Cross-Entropy Loss

Cross-entropy is the standard loss for classification: it measures how far
a predicted probability distribution is from the true label, punishing
confident wrong answers far more than hesitant ones. Logistic regression,
softmax classifiers, and language models all train by minimizing it. It
comes from information theory, where it is the average number of nats
needed to encode outcomes from the true distribution using a code built
for the predicted one.

## How It Works

For a binary label y ∈ {0, 1} and predicted probability p of class 1:

L = −[ y·ln p + (1 − y)·ln(1 − p) ]

Only the term matching the true label survives, so the loss is simply
−ln(probability assigned to the correct class). The categorical version
for a one-hot label over many classes is the same idea:
L = −ln p(true class), where p comes from a softmax. The loss is averaged
over the batch. A key convenience: with a sigmoid or softmax output, the
gradient of cross-entropy with respect to the raw logit simplifies to
p − y, a clean error signal that never saturates the way squared error on
probabilities does.

## Worked Example

Binary case, true label y = 1:

- p = 0.9 → L = −ln 0.9 ≈ 0.1054 (confident and right, small loss)
- p = 0.5 → L = −ln 0.5 ≈ 0.6931 (a coin flip)
- p = 0.1 → L = −ln 0.1 ≈ 2.3026 (confident and wrong, large loss)

By symmetry, y = 0 with p = 0.9 also gives −ln(1 − 0.9) ≈ 2.3026.

Categorical case: the model predicts [0.7, 0.2, 0.1] and the true class is
the first, so L = −ln 0.7 ≈ 0.3567. A uniform guess over 3 classes gives
−ln(1/3) ≈ 1.0986, the natural "knows nothing" baseline; putting only 0.1
on the true class gives 2.3026, worse than guessing uniformly.

Averaging over a batch of three examples whose true-class probabilities
are 0.7, 0.6, and 0.9: losses are 0.3567, 0.5108, and 0.1054, for a mean
loss of about 0.3243. The gradient for the p = 0.9, y = 1 example is
p − y = −0.1, nudging the logit up slightly.

```csharp
// Binary cross-entropy for one example; clip p to avoid log(0).
static double BinaryCrossEntropy(double y, double p)
{
    p = Math.Clamp(p, 1e-15, 1.0 - 1e-15);
    return -(y * Math.Log(p) + (1.0 - y) * Math.Log(1.0 - p));
}

// Categorical: loss is -log of the true class probability.
static double CategoricalCrossEntropy(double[] probs, int trueClass)
    => -Math.Log(Math.Max(probs[trueClass], 1e-15));

// BinaryCrossEntropy(1, 0.9) ≈ 0.1054
// CategoricalCrossEntropy(new[] { 0.7, 0.2, 0.1 }, 0) ≈ 0.3567
```

## When to Use and Pitfalls

Use cross-entropy whenever the output is a probability over classes; use
squared error for plain regression. Pitfalls: feeding it logits instead of
probabilities (frameworks have a separate "with logits" variant that
applies sigmoid/softmax internally — mixing them up silently corrupts
training); forgetting to clip p away from 0 and 1, which produces
infinities; and label noise, since cross-entropy keeps pushing hard on
mislabeled examples precisely because it punishes confident disagreement.

## Key Takeaways

- Cross-entropy for a one-hot label is −ln(probability of the true class).
- p = 0.9 / 0.5 / 0.1 on the true class gives losses 0.1054 / 0.6931 /
  2.3026 — confident errors are punished logarithmically.
- Uniform guessing over k classes costs ln k (≈ 1.0986 for k = 3), a
  useful baseline for judging a trained model.
- With sigmoid/softmax outputs the logit gradient is simply p − y.
