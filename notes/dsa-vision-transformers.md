# Vision Transformers (ViT)

A Vision Transformer applies the standard Transformer encoder, originally designed for sequences of word tokens, directly to images. Instead of convolutions, the image is cut into a grid of fixed-size patches, each patch is flattened and linearly projected into an embedding vector, and self-attention lets every patch exchange information with every other patch from the very first layer. A learnable class token is prepended to the sequence, and its final representation is fed to a small classification head.

## How It Works

- The image is divided into non-overlapping patches, commonly 16x16 pixels each.
- Each patch is flattened into a vector and multiplied by a learned projection matrix to produce a patch embedding of dimension D.
- A learnable class token is added at the front of the sequence; after the encoder, only this token's output is used for classification.
- Learnable positional embeddings are added to every token so the model knows where each patch came from, since attention itself is order-invariant.
- The sequence passes through stacked Transformer encoder blocks: multi-head self-attention, then an MLP, each with residual connections and layer normalization.
- Unlike a CNN, a ViT has almost no built-in image priors: no locality (nearby pixels matter more) and no translation equivariance (a shifted pattern is the same pattern). These inductive biases must be learned from data.
- Because of the weak inductive bias, ViTs typically need large-scale pretraining before they match or beat CNNs; trained on small datasets from scratch they tend to underperform.

## Worked Example

Take a 224x224 RGB image with 16x16 patches:

- Patches along each side: 224 / 16 = 14, so total patches = 14 x 14 = 196.
- Adding the class token gives a sequence length of 196 + 1 = 197 tokens.
- Each raw patch has 16 x 16 x 3 = 768 values before projection.
- If the embedding dimension D is 768, the patch projection is a 768x768 matrix and the positional embedding table has 197 rows of width 768.
- Self-attention computes a 197x197 attention matrix per head, so every patch can attend to all 196 others plus the class token.

## Code Sketch

```csharp
// Number of tokens a ViT sees for a square image.
static int SequenceLength(int imageSize, int patchSize)
{
    int patchesPerSide = imageSize / patchSize;
    int patches = patchesPerSide * patchesPerSide;
    return patches + 1; // +1 for the class token
}

Console.WriteLine(SequenceLength(224, 16)); // 197
```

- Smaller patches (e.g. 8x8) give finer detail but a much longer sequence, and attention cost grows with the square of the sequence length.
- Hybrid models feed CNN feature maps into a Transformer instead of raw patches, combining both inductive biases.
- Because positional embeddings are tied to a fixed grid, changing input resolution at test time requires interpolating them.

- Multi-head attention lets different heads specialize, for example one tracking texture and another tracking object-level grouping.
- Masked autoencoding (MAE) pretrains ViTs by hiding most patches and reconstructing them, reducing the labeled-data requirement.
- Fine-tuning usually keeps the patch size fixed and only replaces the classification head for the new task.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

## Key Takeaways

- ViT treats an image as a sequence of patch tokens plus one class token.
- Positional embeddings supply the spatial information attention lacks.
- Global self-attention from layer one replaces the CNN's gradually growing receptive field.
- Weak inductive bias means more data and pretraining are needed to reach CNN-level accuracy.
