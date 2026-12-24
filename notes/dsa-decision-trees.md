# Decision Trees

A decision tree classifies an example by asking a sequence of yes/no
questions about its features, walking from the root down to a leaf that holds
the predicted class. Training builds the tree greedily: at each node, try
candidate splits (a feature and a threshold), score each split by how much it
reduces impurity in the children, keep the best, and recurse. The result is a
model humans can read directly, which needs no feature scaling and naturally
captures non-linear boundaries and feature interactions.

## How It Works

Two impurity measures dominate. Gini impurity for class proportions p₁…pₖ is
1 - Σ pᵢ²; it is 0 for a pure node and maximal (0.5 for two classes) at a
50/50 mix. Entropy is -Σ pᵢ log₂ pᵢ, measured in bits, and information gain
is the parent's entropy minus the size-weighted average of the children's.
For a numeric feature, candidate thresholds are typically the midpoints
between sorted distinct values; for each one the weighted impurity of the two
children is computed and the split with the largest impurity decrease wins.
Growth stops at limits such as maximum depth, minimum samples per leaf, or a
minimum impurity decrease, because an unrestricted tree memorizes the
training data. Cost-complexity pruning afterwards trims branches that do not
earn their keep on validation data.

## Worked Example

A node holds 8 examples: 5 of class Yes and 3 of class No. Its Gini impurity
is 1 - (5/8)² - (3/8)² = 1 - 25/64 - 9/64 = 30/64 = 0.46875, close to the
maximum 0.5. A candidate split sends 4 examples left, all Yes, and 4 right,
with 1 Yes and 3 No. The left child is pure, Gini 0. The right child's Gini
is 1 - (1/4)² - (3/4)² = 1 - 1/16 - 9/16 = 0.375. The weighted average is
(4/8)·0 + (4/8)·0.375 = 0.1875, so the Gini decrease is
0.46875 - 0.1875 = 0.28125. In entropy terms the parent is about 0.954 bits
and the weighted child entropy is about 0.406 bits, an information gain of
about 0.549 bits. Either way this is a strong split, and the algorithm would
compare it against every other candidate before choosing.

```csharp
static double Gini(int[] classCounts)
{
    int total = classCounts.Sum();
    if (total == 0) return 0;
    double sumSq = 0;
    foreach (int c in classCounts)
    {
        double p = (double)c / total;
        sumSq += p * p;
    }
    return 1.0 - sumSq;
}

// Weighted impurity of a split into left and right children.
static double SplitScore(int[] left, int[] right)
{
    int n = left.Sum() + right.Sum();
    return (left.Sum() * Gini(left) + right.Sum() * Gini(right)) / n;
}
```

## Complexity and Pitfalls

With n examples and d features, a naive split search sorts each feature,
costing roughly O(d · n log n) per level; prediction is O(depth). Pitfalls:
deep trees overfit badly, so cap depth or minimum leaf size and validate;
trees are unstable, since a small data change can flip an early split and
reshape everything below it (the motivation for random forests); and greedy
splitting is myopic, never reconsidering earlier choices. Axis-aligned splits
also approximate diagonal boundaries with a staircase of many small cuts.

## Key Takeaways

- Trees recursively pick the split with the largest impurity decrease,
  measured by Gini impurity or information gain.
- In the example, Gini drops from 0.46875 to a weighted 0.1875, a decrease
  of 0.28125.
- No scaling is needed and the model is interpretable, but unrestricted
  trees memorize the training data.
- Control depth and leaf size, or use ensembles to tame variance.
