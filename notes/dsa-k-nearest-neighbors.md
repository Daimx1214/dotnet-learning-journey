# K-Nearest Neighbors

K-nearest neighbors (KNN) classifies a query point by the majority class among
the k closest training points, where closeness is defined by a distance
metric such as Euclidean or Manhattan distance. It is a lazy learner: there
is no training phase beyond storing the data, and all the work happens at
prediction time. The underlying assumption is that points near each other in
feature space tend to share a label, so the local neighborhood is a good
guide. For regression, the prediction is the mean (or distance-weighted mean)
of the neighbors' values.

## How It Works

Prediction computes the distance from the query to every training point,
selects the k smallest, and votes. The choice of k controls the
bias-variance trade-off: k = 1 gives a jagged boundary that memorizes noise,
while large k smooths the boundary but can wash out small genuine regions.
Odd k avoids ties in binary problems, and distance-weighted voting lets
closer neighbors count more. Because distances mix all features, scaling is
essential — a feature ranging over thousands will drown one ranging over
fractions unless both are standardized. The metric matters too: Euclidean
distance suits continuous geometric data, Manhattan is more robust when
features are independent, and cosine similarity fits text or direction-like
data. KD-trees and ball trees speed up neighbor search in low dimensions.

## Worked Example

Training points: class A at (1, 2), (2, 3), (3, 5); class B at (5, 5),
(6, 6), (7, 5). Classify the query q = (3, 3) with Euclidean distance.
Distances: to (2, 3) is 1.000; to (3, 5) is 2.000; to (1, 2) is √5 ≈ 2.236;
to (5, 5) is √8 ≈ 2.828; to (6, 6) is √18 ≈ 4.243; to (7, 5) is √20 ≈ 4.472.
With k = 1 the nearest neighbor is A, so q is class A. With k = 3 the
neighbors are (2, 3), (3, 5), (1, 2) — all A — a 3-0 vote for A. With k = 5
the vote is 3 A against 2 B, still A but less decisive. Under Manhattan
distance the ordering is similar here: (2, 3) is 1 away, (3, 5) is 2, (1, 2)
is 3, and (5, 5) is 4.

```csharp
static int ClassifyKnn((double X, double Y)[] points, int[] labels,
                       (double X, double Y) query, int k)
{
    var nearest = points
        .Select((p, i) => (Dist: Math.Sqrt(
            (p.X - query.X) * (p.X - query.X) +
            (p.Y - query.Y) * (p.Y - query.Y)), Label: labels[i]))
        .OrderBy(t => t.Dist)
        .Take(k);
    return nearest.GroupBy(t => t.Label)
                  .MaxBy(g => g.Count())!.Key;
}
```

## Complexity and Pitfalls

Naive prediction is O(n·d) per query and storage is O(n·d); there is no
training cost, which also means no model to inspect. The big pitfall is the
curse of dimensionality: as d grows, distances concentrate — the nearest and
farthest points become almost equally far — so "neighborhood" stops meaning
anything, and the data needed grows exponentially. Irrelevant features
poison the distance just as surely as unscaled ones. KNN also suffers with
class imbalance, since majority-class points crowd every neighborhood, and
it is slow at prediction time on large datasets without an index structure.

## Key Takeaways

- KNN votes among the k closest stored examples; small k is high-variance,
  large k over-smooths.
- For q = (3, 3), distances 1.000, 2.000, 2.236 make the k = 3 vote 3-0
  for class A.
- Standardize features and drop irrelevant ones, or the distance metric
  lies.
- High dimensions break the notion of "near"; reduce dimension first.
