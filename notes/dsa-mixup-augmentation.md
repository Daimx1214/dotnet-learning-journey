# Mixup Data Augmentation

Mixup is a data augmentation technique that trains a model on convex combinations of pairs of training examples instead of only on the original examples. Both the inputs and the labels are interpolated with the same coefficient, so the model learns to behave linearly between training points. This regularises the model, reduces memorisation of individual examples, and tends to improve robustness and calibration.

## How It Works

- Draw two examples `(x_i, y_i)` and `(x_j, y_j)` from the training set, where the labels are one-hot vectors.
- Draw a mixing coefficient `lambda` from a Beta distribution, `lambda ~ Beta(alpha, alpha)`. Common values are `alpha = 0.2` for image classification, which usually gives `lambda` near 0 or 1 (mostly one example, lightly blended), while larger `alpha` gives more even mixes.
- Form the virtual example `x = lambda * x_i + (1 - lambda) * x_j` and the virtual label `y = lambda * y_i + (1 - lambda) * y_j`.
- Train on these virtual examples with a soft-target loss such as cross-entropy against the mixed label, which works because the mixed label is a valid probability distribution.
- Equivalently, the loss can be computed as `lambda * CE(prediction, y_i) + (1 - lambda) * CE(prediction, y_j)`, which is how many implementations do it.
- Mixup is applied per batch during training only; at test time the model sees ordinary, unmixed inputs.

## Worked Example

Take two small input vectors and one-hot labels over 3 classes:

- `x_i = [1, 0, 2]`, `y_i = [1, 0, 0]`
- `x_j = [0, 4, 1]`, `y_j = [0, 1, 0]`
- Suppose the sampled coefficient is `lambda = 0.7`.

Mixed input, element by element:

- First element: `0.7 * 1 + 0.3 * 0 = 0.7`
- Second element: `0.7 * 0 + 0.3 * 4 = 1.2`
- Third element: `0.7 * 2 + 0.3 * 1 = 1.4 + 0.3 = 1.7`
- So `x = [0.7, 1.2, 1.7]`.

Mixed label: `y = 0.7 * [1, 0, 0] + 0.3 * [0, 1, 0] = [0.7, 0.3, 0]`. The model is trained to output 70% for class 0 and 30% for class 1 on this blended input, rather than being forced to pick one class outright.

## Code Sketch

```csharp
// Mix two examples and their one-hot labels with coefficient lambda.
(double[] X, double[] Y) Mixup(
    double[] xi, double[] yi, double[] xj, double[] yj, double lambda)
{
    var x = new double[xi.Length];
    var y = new double[yi.Length];
    for (int i = 0; i < xi.Length; i++)
        x[i] = lambda * xi[i] + (1 - lambda) * xj[i];
    for (int i = 0; i < yi.Length; i++)
        y[i] = lambda * yi[i] + (1 - lambda) * yj[i];
    return (x, y);
}

var (x, y) = Mixup(new[] { 1.0, 0, 2 }, new[] { 1.0, 0, 0 },
                   new[] { 0.0, 4, 1 }, new[] { 0.0, 1, 0 }, 0.7);
// x = [0.7, 1.2, 1.7], y = [0.7, 0.3, 0]
Console.WriteLine(string.Join(", ", x));
```

In practice `lambda` is sampled once per batch (or per pair) from `Beta(alpha, alpha)`, and the second example is usually just the batch shuffled, so mixing is a cheap vectorised operation.

## Key Takeaways

- Mixup interpolates inputs and labels together: `x = lambda*x_i + (1-lambda)*x_j`, same for `y`.
- `lambda ~ Beta(alpha, alpha)` controls how even the blends are; small `alpha` keeps mixes close to one original example.
- Soft mixed labels discourage overconfidence and encourage linear behaviour between training points.
- It is training-only augmentation and combines well with standard losses via soft targets.
