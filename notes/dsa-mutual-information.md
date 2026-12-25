# Mutual Information

Mutual information (MI) measures how much knowing one random variable reduces
uncertainty about another. Unlike correlation, which only detects linear
relationships between numbers, MI works for any variables (categories, words,
images) and detects any statistical dependence, linear or not. It is used for
feature selection in machine learning, aligning medical images, measuring
channel capacity in communications, and deciding which questions in a decision
tree split the data best.

## How It Works

MI is defined through entropy: I(X; Y) = H(X) + H(Y) - H(X, Y), where H(X, Y)
is the joint entropy. Equivalently,
I(X; Y) = Σ p(x, y) · log₂( p(x, y) / (p(x)·p(y)) ), which compares the
actual joint distribution with the product of marginals that independence
would predict. If X and Y are independent, every ratio is 1 and MI is 0. If Y
is a deterministic function of X, MI equals H(Y): knowing X removes all
uncertainty about Y. MI is symmetric, I(X; Y) = I(Y; X), and never negative.
It is also exactly the KL divergence between the joint distribution and the
independent product distribution.

## Worked Example

Let X be a fair coin, and let Y be X passed through a noisy channel that flips
the bit with probability 0.1. The joint distribution is
p(0,0) = p(1,1) = 0.45 and p(0,1) = p(1,0) = 0.05. Both marginals are fair,
so H(X) = H(Y) = 1 bit. The joint entropy is
H(X, Y) = -(2·0.45·log₂ 0.45 + 2·0.05·log₂ 0.05) ≈ 1.469 bits. Therefore
I(X; Y) = 1 + 1 - 1.469 ≈ 0.531 bits. Interpretation: observing Y tells you a
little over half a bit about X. That matches the channel view: the flip
uncertainty is H([0.9, 0.1]) ≈ 0.469 bits, and 1 - 0.469 = 0.531. If the flip
probability were 0, MI would be the full 1 bit; at 0.5, Y is pure noise and MI
drops to 0.

```csharp
// Mutual information in bits from a joint probability table joint[x, y].
static double MutualInformation(double[,] joint)
{
    int nx = joint.GetLength(0), ny = joint.GetLength(1);
    var px = new double[nx];
    var py = new double[ny];
    for (int x = 0; x < nx; x++)
        for (int y = 0; y < ny; y++) { px[x] += joint[x, y]; py[y] += joint[x, y]; }

    double mi = 0;
    for (int x = 0; x < nx; x++)
        for (int y = 0; y < ny; y++)
            if (joint[x, y] > 0)
                mi += joint[x, y] * Math.Log2(joint[x, y] / (px[x] * py[y]));
    return mi;
}
// joint = {{0.45, 0.05}, {0.05, 0.45}} gives ≈ 0.531 bits
```

## Complexity and Pitfalls

From a joint table with a × b cells the computation is O(a·b); the real cost is
estimating that table from data. Pitfalls: plug-in MI from finite samples is
biased upward, so even independent variables show positive MI, worse when
there are many bins and few samples. Binning continuous variables is arbitrary
and changes the answer; k-nearest-neighbour estimators avoid bins but bring
their own assumptions. MI also says nothing about direction or causation:
high MI between ice-cream sales and drownings reflects a shared cause, summer,
not a causal link.

## Key Takeaways

- I(X; Y) = H(X) + H(Y) - H(X, Y): the uncertainty about one variable removed
  by knowing the other, in bits.
- A fair coin through a 10%-flip channel gives MI ≈ 0.531 bits, between the
  independent (0) and noiseless (1) extremes.
- MI detects any dependence, not just linear correlation, and is symmetric
  and non-negative.
- Finite-sample estimates are biased upward; beware many bins, few samples,
  and causal conclusions.
