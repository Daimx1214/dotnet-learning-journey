# Contrastive Learning and the NT-Xent Loss (SimCLR)

Contrastive learning trains an encoder without labels by teaching it which inputs should have similar representations and which should not. In SimCLR, each image is augmented twice (crop, colour jitter, blur, and so on); the two views of the same image form a positive pair that should end up close in embedding space, while views of other images in the batch act as negatives that should stay apart.

## How It Works

- A batch of `N` images produces `2N` augmented views, each passed through the encoder and a small projection head to give an embedding.
- Embeddings are L2-normalised, so similarity between two views is their cosine similarity, in `[-1, 1]`.
- For one anchor view, its positive is the other view of the same image; the remaining `2N - 2` views are negatives.
- The NT-Xent (normalised temperature-scaled cross-entropy) loss is a softmax classification problem: pick the positive out of all candidates, where each candidate's logit is `similarity / tau`.
- The temperature `tau` controls sharpness. A small `tau` makes the softmax concentrate on the hardest negatives and penalises even moderately similar negatives heavily; a large `tau` softens all differences.
- The loss is computed for every view as anchor and averaged, so each positive pair is scored in both directions.
- No labels are needed, but the method leans on augmentation quality and reasonably large batches so that negatives are plentiful and varied.

A related detail is that false negatives can occur: another image in the batch may actually show the same class as the anchor, yet the loss still pushes it away. Large, diverse batches make this relatively rare.

That is also why augmentation strength matters: views that are too easy teach little, while views that destroy the object's identity make the positive pair impossible to match.

## Worked Example

Take one anchor whose positive has cosine similarity `0.8`, with three negatives at similarities `0.1`, `-0.2`, and `0.3`. Use temperature `tau = 0.5`.

- Divide by `tau`: logits are `0.8/0.5 = 1.6`, `0.1/0.5 = 0.2`, `-0.2/0.5 = -0.4`, `0.3/0.5 = 0.6`.
- Exponentiate: `exp(1.6) = 4.9530`, `exp(0.2) = 1.2214`, `exp(-0.4) = 0.6703`, `exp(0.6) = 1.8221`.
- Sum of exponentials: `4.9530 + 1.2214 + 0.6703 + 1.8221 = 8.6669`.
- Softmax probability of the positive: `4.9530 / 8.6669 = 0.5715`.
- NT-Xent loss for this anchor: `-log(0.5715) = 0.5595`.

So even though the positive is clearly the most similar, the model still assigns it only about 57% probability, because the negative at similarity `0.3` takes a sizeable share. Training pushes the positive similarity up and the negative similarities down until that probability approaches 1 and the loss approaches 0.

## Code Sketch

```csharp
// NT-Xent loss for one anchor: similarities[0] is the positive.
double NtXent(double[] similarities, double tau)
{
    double sum = 0.0;
    foreach (double s in similarities)
        sum += Math.Exp(s / tau);

    double pPositive = Math.Exp(similarities[0] / tau) / sum;
    return -Math.Log(pPositive);
}

double loss = NtXent(new[] { 0.8, 0.1, -0.2, 0.3 }, tau: 0.5);
Console.WriteLine($"loss = {loss:F4}"); // 0.5595
```

In practice the similarities come from a full `2N x 2N` cosine-similarity matrix of the batch, the diagonal (self-similarity) is masked out, and the same computation runs for every row.

## Key Takeaways

- SimCLR learns from augmented view pairs: same image means similar embedding, different images mean dissimilar.
- NT-Xent is just cross-entropy where the correct class is the positive pair and logits are `similarity / tau`.
- Temperature strongly affects how hard negatives are punished; it is a key hyperparameter, not a detail.
- The learned encoder (not the projection head) is what transfers to downstream tasks.
