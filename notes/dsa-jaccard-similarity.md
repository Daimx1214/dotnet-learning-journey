# Jaccard Similarity

Jaccard similarity compares two sets by the fraction of their combined
elements that they share. It answers questions like: how much do these two
users' purchased-product sets overlap, how similar are these two documents'
word sets, or how close is a predicted segmentation mask to the ground truth
(where it is called Intersection over Union, IoU). Because it only cares about
membership, not counts or order, it suits tags, baskets, shingles of text, and
binary features.

## How It Works

For sets A and B, J(A, B) = |A ∩ B| / |A ∪ B|: shared elements divided by all
distinct elements. The value lies in [0, 1], with 1 for identical sets and 0
for disjoint ones. The matching distance, 1 - J, is a true metric. A useful
identity keeps computation cheap: |A ∪ B| = |A| + |B| - |A ∩ B|, so only the
intersection size is needed beyond the two set sizes. For very large sets,
MinHash estimates Jaccard similarity from small sketches: hash every element,
keep the minimum hash of each set under several hash functions, and the
fraction of matching minima approximates J. That trick powers near-duplicate
detection over billions of web pages. A weighted variant, using min and max of
counts, generalizes Jaccard to multisets.

## Worked Example

Let A = {1, 2, 3, 5} and B = {2, 3, 4, 5, 6}, say two users' purchased item
ids. The intersection is {2, 3, 5}, size 3. The union is {1, 2, 3, 4, 5, 6},
size 6, which also matches |A| + |B| - |A ∩ B| = 4 + 5 - 3 = 6. So
J(A, B) = 3/6 = 0.5: half of everything either user bought was bought by
both. The Jaccard distance is 1 - 0.5 = 0.5. For contrast, if B were
{1, 2, 3, 5} the similarity would be 4/4 = 1, and if B were {7, 8} it would
be 0/6 = 0. Note the asymmetry trap: A sharing 3 of its 4 items sounds like
75% overlap from A's viewpoint, but Jaccard penalizes B's extra items too,
giving 0.5. When one-directional containment is what you want, the overlap
coefficient |A ∩ B| / min(|A|, |B|) = 3/4 = 0.75 is the right measure instead.

```csharp
// Jaccard similarity of two sets; two empty sets count as identical.
static double JaccardSimilarity<T>(HashSet<T> a, HashSet<T> b)
{
    if (a.Count == 0 && b.Count == 0) return 1.0;
    int intersection = a.Count(b.Contains);
    int union = a.Count + b.Count - intersection;
    return (double)intersection / union;
}
// A = {1,2,3,5}, B = {2,3,4,5,6}: intersection 3, union 6, J = 0.5
```

## Complexity and Pitfalls

With hash sets, computing the intersection costs O(min(|A|, |B|)) average
time, iterating the smaller set and probing the larger. Pitfalls: the empty
set case divides by zero, so define it by convention (both empty usually
counts as similarity 1, one empty as 0). Jaccard ignores frequency: a word
appearing fifty times counts the same as one appearing once, so use cosine
similarity when counts matter. It is also sensitive to set size imbalance, as
the worked example shows, and for tiny sets the score jumps in coarse steps,
so a single element can swing it dramatically.

## Key Takeaways

- J(A, B) = |A ∩ B| / |A ∪ B|, in [0, 1]; 1 - J is a proper distance.
- A = {1, 2, 3, 5}, B = {2, 3, 4, 5, 6} gives intersection 3, union 6,
  J = 0.5, while the overlap coefficient would give 0.75.
- Use |A ∪ B| = |A| + |B| - |A ∩ B| to avoid building the union, and MinHash
  sketches to estimate J for huge sets.
- Define the empty-set convention, and switch to cosine similarity when
  element counts matter.
