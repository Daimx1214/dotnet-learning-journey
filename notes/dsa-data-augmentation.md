# Data Augmentation

Data augmentation artificially expands a training set by applying
label-preserving transformations to existing examples: flipping, cropping
or rotating images, adding noise to audio, or synonym replacement in
text. The model sees more varied inputs, learns invariances the
transformations encode, and overfits less — often the cheapest accuracy
gain available when collecting more labeled data is expensive.

## How It Works

Each epoch, every training example is transformed randomly on the fly, so
the model rarely sees the exact same input twice. Common image
operations: horizontal flip, random crop/resize, small rotations, color
jitter, cutout (masking a patch). **Mixup** blends two examples and their
labels: x = λx₁ + (1−λ)x₂ with the same blend for labels, which smooths
decision boundaries. The key constraint is label preservation: the
transformation must not change what the correct label is. A horizontally
flipped cat is still a cat; a flipped digit "6" is not a valid "6", and
rotating text 180° destroys readability. Augmentation is applied to the
training set only — validation and test data stay clean (test-time
augmentation, averaging predictions over transforms, is a separate
technique).

## Worked Example

Suppose you have 1,000 labeled images and, per epoch, each image gets a
random horizontal flip (2 possibilities) and one of 5 random crops.

- Distinct variants per image: 2 × 5 = 10.
- Effective dataset size: 1,000 × 10 = 10,000 distinct inputs the model
  can draw from, even though only 1,000 originals exist.
- Over 20 epochs the model processes 20,000 image presentations, most of
  them variants it has not seen in exactly that form before.

Mixup example: blending pixel values 10 and 20 with λ = 0.7 gives
0.7·10 + 0.3·20 = 7 + 6 = 13, and if the labels are one-hot "cat" and
"dog", the target becomes 0.7·cat + 0.3·dog. The model is trained to be
70% confident, which discourages overconfident memorization.

```csharp
// Random horizontal flip + brightness jitter for a grayscale image.
// The label is unchanged, so the same target is reused.
static double[,] Augment(double[,] img, Random rng)
{
    int h = img.GetLength(0), w = img.GetLength(1);
    bool flip = rng.NextDouble() < 0.5;
    double brightness = 0.9 + 0.2 * rng.NextDouble(); // 0.9 .. 1.1
    var outImg = new double[h, w];
    for (int i = 0; i < h; i++)
        for (int j = 0; j < w; j++)
        {
            int srcJ = flip ? w - 1 - j : j;
            outImg[i, j] = Math.Clamp(img[i, srcJ] * brightness, 0, 1);
        }
    return outImg;
}
```

## Complexity and Pitfalls

Augmentation adds per-example CPU cost during training, usually done in
data-loader workers so the GPU is not starved. Pitfalls: transformations
that break labels (vertical flips for digits, aggressive crops that cut
out the object); augmenting validation data, which corrupts model
selection; and over-augmenting, making the training distribution unlike
real data. Augmentation cannot invent genuinely new information — it
encodes invariances you already believe in, and wrong beliefs hurt.

## Key Takeaways

- Augmentation expands data with label-preserving random transforms.
- Example: 1,000 images × (2 flips × 5 crops) = 10,000 variants.
- Mixup blends inputs and labels (λ = 0.7: 10 and 20 blend to 13).
- Apply to training data only, and only transforms that keep the label
  valid for your domain.
