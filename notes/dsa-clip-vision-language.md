# CLIP: Contrastive Vision-Language Pretraining

CLIP (Contrastive Language-Image Pre-training) learns a shared embedding space for images and text. It is trained on image-caption pairs scraped from the web: a matching caption should land near its image in the shared space, while the other captions in the batch should not. Because text can describe arbitrary concepts, the trained model can classify images into categories it was never explicitly trained on, simply by comparing the image against text prompts.

## How It Works

- Two separate encoders are used: an image encoder (for example a vision transformer) and a text encoder (a transformer over tokens).
- Both outputs are projected to the same dimension and L2-normalised, so their dot product is a cosine similarity.
- For a batch of `N` image-caption pairs, all `N x N` image-text similarities form a matrix; the diagonal entries are the true pairs.
- Training uses a symmetric cross-entropy: each image must pick its caption out of the row, and each caption must pick its image out of the column. The two losses are averaged.
- Similarities are multiplied by a learned temperature scale before the softmax, which sharpens the distribution.
- Zero-shot classification: write one prompt per class, such as "a photo of a dog", embed all prompts, embed the image, and predict the class whose prompt has the highest similarity to the image. No task-specific training data is involved.

## Worked Example

Take a batch of 3 pairs and suppose the scaled similarity (logit) matrix, images as rows and captions as columns, is:

```text
        cap1  cap2  cap3
img1     2.0   0.5   0.1
img2     0.3   1.8   0.4
img3     0.2   0.6   2.2
```

Row-wise softmax for image 1: exponentials are `exp(2.0) = 7.389`, `exp(0.5) = 1.649`, `exp(0.1) = 1.105`, summing to `10.143`. The probability of its true caption is `7.389 / 10.143 = 0.7285`, giving a loss of `-log(0.7285) = 0.3168`.

Doing the same for every row:

- Row losses: `0.3168`, `0.3851`, `0.2906` — mean `0.3308`.
- Column losses (caption picks its image): `0.2986`, `0.4534`, `0.2529` — mean `0.3350`.
- Symmetric CLIP loss: `(0.3308 + 0.3350) / 2 = 0.3329`.

The diagonal already dominates each row and column, so the loss is low but not zero; training keeps increasing the diagonal similarities relative to the off-diagonal ones.

## Code Sketch

```csharp
// Symmetric cross-entropy over an N x N logit matrix.
double ClipLoss(double[,] logits)
{
    int n = logits.GetLength(0);
    double total = 0.0;
    for (int i = 0; i < n; i++)
    {
        double rowSum = 0, colSum = 0;
        for (int j = 0; j < n; j++)
        {
            rowSum += Math.Exp(logits[i, j]); // image i over captions
            colSum += Math.Exp(logits[j, i]); // caption i over images
        }
        total += -Math.Log(Math.Exp(logits[i, i]) / rowSum);
        total += -Math.Log(Math.Exp(logits[i, i]) / colSum);
    }
    return total / (2 * n);
}
```

Zero-shot prediction reuses the same similarity: embed the image once, embed each class prompt, and take the argmax of the dot products.

## Key Takeaways

- CLIP aligns two encoders, one for images and one for text, in a single normalised embedding space.
- Training is symmetric cross-entropy over the batch similarity matrix, with true pairs on the diagonal.
- Text prompts turn classification into a similarity lookup, enabling zero-shot prediction on unseen label sets.
- Prompt wording matters: descriptive prompts generally work better than a bare class name.
