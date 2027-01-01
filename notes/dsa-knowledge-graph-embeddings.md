# Knowledge Graph Embeddings and TransE

A knowledge graph stores facts as triples (head, relation, tail), such as (Paris, capitalOf, France). Knowledge graph embeddings assign every entity and relation a dense vector so that true triples score better than false ones, enabling link prediction: guessing missing facts. TransE is the foundational model, built on the idea that a relation acts as a translation in vector space.

## How It Works

- Each entity and each relation gets a learned embedding vector of dimension d, initialized randomly.
- TransE scores a triple by distance: score(h, r, t) = ||h + r - t||, using L1 or L2 norm; smaller is more plausible.
- Training uses corrupted triples as negatives: replace the head or tail with a random entity to make a false fact.
- The margin ranking loss is L = max(0, gamma + d(h, r, t) - d(h', r, t')), pushing true triples at least gamma closer than corrupted ones.
- After training, link prediction ranks candidate tails by distance ||h + r - t_candidate|| and returns the nearest entities.
- Evaluation uses ranking metrics such as Mean Reciprocal Rank (MRR) and Hits@10 over held-out triples.
- TransE struggles with one-to-many and symmetric relations, which motivated later models such as RotatE (rotations in complex space) and ComplEx.

## Worked Example

Take 3-dimensional embeddings h = [1.0, 0.5, -0.5] and r = [0.2, -0.3, 0.8]. The predicted tail is h + r = [1.2, 0.2, 0.3]. Compare two candidates:

- True tail t = [1.3, 0.1, 0.4]: difference = [-0.1, 0.1, -0.1], distance = sqrt(0.01 + 0.01 + 0.01) = sqrt(0.03) = 0.1732.
- Corrupted tail t' = [-1.0, 2.0, 0.0]: difference = [2.2, -1.8, 0.3], distance = sqrt(4.84 + 3.24 + 0.09) = sqrt(8.17) = 2.8583.

The true triple is far closer, as intended. With margin gamma = 3.0, the ranking loss is max(0, 3.0 + 0.1732 - 2.8583) = 0.3149, still positive, so gradient descent keeps pulling h + r toward t and pushing it away from t'. Once the gap exceeds gamma, the loss hits zero and this pair stops contributing gradient.

## Code Sketch

```csharp
// TransE distance: ||h + r - t|| (L2). Smaller = more plausible.
static double TransEDistance(double[] h, double[] r, double[] t)
{
    double sum = 0;
    for (int i = 0; i < h.Length; i++)
    {
        double diff = h[i] + r[i] - t[i];
        sum += diff * diff;
    }
    return Math.Sqrt(sum);
}
// h=[1.0,0.5,-0.5], r=[0.2,-0.3,0.8]
// true tail distance = 0.1732, corrupted tail = 2.8583
```

- Negative sampling quality drives results: uniformly random corruptions are usually too easy, so hard-negative strategies help.
- Embeddings only cover entities seen in training; new entities need inductive methods or side information.
- Distance is not probability, so scores are comparable within a query ranking, not across different relations.

## Key Takeaways

- TransE models a relation as a translation: h + r should land near t for true triples.
- Margin ranking loss against corrupted triples is the standard training objective.
- Link prediction is nearest-neighbor search around the point h + r.
- Later models (RotatE, ComplEx, DistMult) fix TransE's weaknesses on symmetric and one-to-many relations.
