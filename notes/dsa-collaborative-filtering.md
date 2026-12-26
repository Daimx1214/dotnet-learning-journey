# Collaborative Filtering with Cosine Similarity

Collaborative filtering recommends items by learning from other people's behavior instead of item content: users who agreed in the past tend to agree in the future. It powered early recommender systems (and still sits inside many modern ones) because it needs nothing but a ratings matrix.

## How It Works

Start with a user-item ratings matrix, mostly empty. There are two classic neighborhood views:

- **User-based CF:** find users similar to the target user, and predict a rating as a similarity-weighted average of their ratings for that item.
- **Item-based CF:** find items similar to ones the user already liked. Item similarities are more stable than user similarities (items change less than tastes), so item-based CF often scales and performs better in practice.

Similarity is usually cosine similarity over the entries both sides have rated:

```text
sim(u, v) = sum_i r_ui * r_vi / ( sqrt(sum_i r_ui^2) * sqrt(sum_i r_vi^2) )
```

Cosine measures the angle between rating vectors, ignoring magnitude, so a generous rater and a strict rater with the same taste pattern still look similar. A common refinement subtracts each user's mean rating before predicting, which corrects for strict vs generous raters.

## Worked Example

Ratings (1-5, `-` = not rated) for three users and four items:

| User | Item 1 | Item 2 | Item 3 | Item 4 | Mean |
|------|--------|--------|--------|--------|------|
| A | 5 | 3 | - | 4 | 4.00 |
| B | 4 | - | 5 | 4 | 4.33 |
| C | 1 | 5 | 4 | - | 3.33 |

Predict A's rating for item 3 using user-based CF. Cosine similarities over co-rated items only:

- sim(A, B): co-rated items 1 and 4, vectors (5, 4) and (4, 4). Dot product `5*4 + 4*4 = 36`; norms `sqrt(41) = 6.403` and `sqrt(32) = 5.657`; sim = 36 / 36.222 = **0.994**.
- sim(A, C): co-rated items 1 and 2, vectors (5, 3) and (1, 5). Dot product `5*1 + 3*5 = 20`; norms `sqrt(34) = 5.831` and `sqrt(26) = 5.099`; sim = 20 / 29.732 = **0.673**.

Plain weighted average of B's and C's item-3 ratings:

```text
pred = (0.994 * 5 + 0.673 * 4) / (0.994 + 0.673) = 4.596
```

Mean-centered version, which accounts for B rating generously and C strictly:

```text
pred = mean_A + [0.994 * (5 - 4.33) + 0.673 * (4 - 3.33)] / (0.994 + 0.673)
     = 4.00 + 0.667 = 4.667
```

Either way A is predicted to like item 3 (about 4.6 out of 5), driven mainly by B, whose taste matches A's almost perfectly.

```csharp
double CosineSimilarity(double?[] u, double?[] v)
{
    double dot = 0, normU = 0, normV = 0;
    for (int i = 0; i < u.Length; i++)
    {
        if (u[i] is null || v[i] is null) continue; // co-rated items only
        dot += u[i]!.Value * v[i]!.Value;
        normU += u[i]!.Value * u[i]!.Value;
        normV += v[i]!.Value * v[i]!.Value;
    }
    return dot / (Math.Sqrt(normU) * Math.Sqrt(normV));
}

// CosineSimilarity(A={5,3,null,4}, B={4,null,5,4}) == 0.994
```

## When to Use

- Use CF when you have plenty of interaction data but weak item metadata; it discovers taste patterns no content feature would capture.
- **Cold start** is the big weakness: a brand-new user has no ratings, so no similarities exist, and a brand-new item has never been rated, so it can never be recommended. Fallbacks include popularity lists, content-based features, onboarding questions, and hybrid models.
- Sparsity hurts: with millions of items, two users may share almost no co-rated items, making similarities noisy. Matrix factorization (learned user/item embeddings) is the usual next step.
- Beware popularity bias and feedback loops: recommended items get more ratings and get recommended more, starving the long tail.

## Key Takeaways

- User-based CF predicts from similar users; item-based CF predicts from similar items and is usually more stable.
- Cosine similarity over co-rated items gives sim(A,B) = 0.994 and sim(A,C) = 0.673 in the example.
- The predicted rating for A on item 3 is 4.596 (plain) or 4.667 (mean-centered).
- Cold start for new users and items is CF's core failure mode; hybrids with content features are the standard fix.
