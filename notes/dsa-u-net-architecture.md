# U-Net Architecture

U-Net is an encoder-decoder convolutional network designed for biomedical image segmentation, where labeled training images are scarce and precise localization matters. Its shape gives it the name: a contracting path on the left that captures context by downsampling, a bottleneck at the bottom, and an expansive path on the right that restores resolution. The defining feature is the skip connections that concatenate feature maps from the contracting path directly into the corresponding levels of the expansive path, so fine spatial detail bypasses the bottleneck entirely.

## How It Works

- Contracting path: repeated blocks of two 3x3 convolutions with ReLU, followed by 2x2 max pooling that halves the spatial size and doubles the channel count at each level.
- Bottleneck: the deepest, smallest, widest feature map, holding the most global context.
- Expansive path: each step upsamples the feature map 2x (transposed convolution or interpolation), halving channels.
- Skip connection: the upsampled map is concatenated along the channel axis with the contracting-path map of the same spatial size, then convolutions fuse them.
- Concatenation (rather than addition) preserves the encoder features untouched and lets the decoder choose how to use them; this doubles the channel count entering each decoder block.
- A final 1x1 convolution maps features to per-pixel class scores.
- The original paper used valid (unpadded) convolutions, so outputs were smaller than inputs; modern implementations usually pad to keep sizes equal.
- Strong data augmentation let the original model train well on very few annotated biomedical images.

## Worked Example

Input 256x256, base width 64 channels, four downsampling steps:

- Level 1 (contracting): 256x256, 64 channels. Pool to 128x128.
- Level 2: 128x128, 128 channels. Pool to 64x64.
- Level 3: 64x64, 256 channels. Pool to 32x32.
- Level 4: 32x32, 512 channels. Pool to 16x16.
- Bottleneck: 16x16, 1024 channels.
- Expansive step 1: upsample bottleneck to 32x32 with 512 channels, concatenate with level 4's 512 channels -> 1024 channels at 32x32, then convolutions reduce back toward 512.
- The same pattern repeats up to 256x256, ending with a 1x1 convolution to the number of classes, e.g. 2 for foreground/background.

## Code Sketch

```csharp
// Channel and spatial sizes down the contracting path.
static void PrintLevels(int inputSize, int baseChannels, int depth)
{
    int size = inputSize, channels = baseChannels;
    for (int level = 0; level <= depth; level++)
    {
        Console.WriteLine($"{size}x{size}, {channels} channels");
        size /= 2;       // max pooling halves resolution
        channels *= 2;   // ... and the next block doubles width
    }
}

PrintLevels(256, 64, 4);
// 256x256, 64 / 128x128, 128 / 64x64, 256 / 32x32, 512 / 16x16, 1024
```

- The same U shape appears far beyond segmentation: it is the denoising backbone inside many diffusion image models.
- 3D U-Net extends the convolutions to volumetric medical scans such as CT and MRI.
- Variants replace concatenation with attention gates on the skip connections to suppress irrelevant encoder features.

## Key Takeaways

- U-Net = contracting path + bottleneck + expansive path, shaped like a U.
- Skip connections concatenate encoder detail into the decoder at matching sizes.
- Spatial size halves and channels double per level going down, and reverse going up.
- Built for biomedical segmentation with little labeled data; now a general dense-prediction backbone.
