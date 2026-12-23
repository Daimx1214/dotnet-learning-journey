# The Perceptron

The perceptron is the simplest linear classifier: it predicts the sign of
w · x + b, where w is a weight vector and b a bias. Geometrically, the equation
w · x + b = 0 is a hyperplane, and the prediction says which side of it the
point lies on. Training adjusts w and b only when a training point is
misclassified, nudging the hyperplane toward classifying it correctly. Rosenblatt
introduced it in 1958, and it remains the clearest window into how linear models
learn.

## The Update Rule

For a training point x with label y in {+1, -1}, predict sign(w · x + b). If
y * (w · x + b) <= 0 the point is wrong (or exactly on the boundary), so update
w := w + eta * y * x and b := b + eta * y, with learning rate eta, often 1.
Correctly classified points cause no change. The perceptron convergence theorem
says that if the data is linearly separable with margin gamma, the algorithm
makes at most (R / gamma)^2 mistakes, where R is the largest point norm, and
then separates the data perfectly. If the data is not separable, it never
settles, which is the famous limitation Minsky and Papert highlighted with XOR.

## Worked Example

Train on four points: (2,1) and (-1,2) labelled +1, (-2,-1) and (1,-2)
labelled -1. Start with w = (0,0), b = 0, eta = 1.

```text
(2,1),  y=+1: score 0, wrong  -> w = (2,1),  b = 1
(-1,2), y=+1: score -2+2+1 = 1, correct, no change
(-2,-1),y=-1: score -4-1+1 = -4, correct, no change
(1,-2), y=-1: score 2-2+1 = 1, wrong -> w = (1,3), b = 0
```

Now the scores are 5, 5, -5, -5 for the four points, all with the correct sign,
so a second epoch makes no updates and training has converged with w = (1,3),
b = 0. The separating line is x + 3y = 0.

```csharp
static (double[] W, double B) TrainPerceptron(
    double[][] xs, int[] ys, int epochs)
{
    int d = xs[0].Length;
    var w = new double[d];
    double b = 0;
    for (int epoch = 0; epoch < epochs; epoch++)
    {
        bool anyMistake = false;
        for (int i = 0; i < xs.Length; i++)
        {
            double score = b;
            for (int j = 0; j < d; j++) score += w[j] * xs[i][j];
            if (ys[i] * score <= 0)
            {
                for (int j = 0; j < d; j++) w[j] += ys[i] * xs[i][j];
                b += ys[i];
                anyMistake = true;
            }
        }
        if (!anyMistake) break; // separated
    }
    return (w, b);
}
```

## Complexity and Pitfalls

Each epoch costs O(n d) for n points in d dimensions. Pitfalls: non-separable
data makes it cycle forever, so cap epochs and consider the averaged perceptron
or a margin-based method like SVM or logistic regression; the found hyperplane
depends on point order and is not the maximum-margin one, so it can generalize
poorly when the margin is tiny; feature scaling changes the geometry and the
effective margin; and treating a zero score as correct can stop training with
points sitting exactly on the boundary.

## Key Takeaways

- Predict sign(w · x + b); update only on mistakes: w += y x, b += y.
- On the four example points it converges in one epoch to w = (1, 3), b = 0,
  with scores 5, 5, -5, -5.
- Separable data is guaranteed to be separated after finitely many mistakes.
- Non-separable data (like XOR) never converges; use a richer model there.
