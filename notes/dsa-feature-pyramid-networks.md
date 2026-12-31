# Feature Pyramid Networks (FPN)

Objects appear at many sizes, but a plain convolutional backbone produces feature maps that trade resolution for meaning: early layers are large and detailed but semantically weak, while deep layers are small and semantically strong but spatially coarse. A Feature Pyramid Network combines both by building a top-down pathway that upsamples deep features and merges them with earlier, higher-resolution features through lateral connections. The result is a pyramid of feature maps, all semantically rich, at several resolutions, so small and large objects each get a suitable level to be detected on.

## How It Works

- The backbone produces feature maps C2, C3, C4, C5 at strides 4, 8, 16, and 32 relative to the input.
- A lateral 1x1 convolution projects each backbone map to a common channel width (often 256).
- Starting from the deepest map, each level is upsampled 2x (nearest neighbor) and added element-wise to the lateral output of the next-shallower level.
- A 3x3 convolution after each merge smooths the aliasing introduced by upsampling, producing pyramid levels P2, P3, P4, P5.
- Detection heads run on every pyramid level: fine levels (P2, P3) catch small objects, coarse levels (P4, P5) catch large ones.
- Because all levels share the same channel width, the same head design can be reused across levels.
- FPN adds little computation compared with running the backbone on an image pyramid, which was the older multi-scale approach.

## Worked Example

Input image 640x640, backbone strides 4, 8, 16, 32:

- C2 / P2: 640 / 4 = 160, so 160x160.
- C3 / P3: 640 / 8 = 80, so 80x80.
- C4 / P4: 640 / 16 = 40, so 40x40.
- C5 / P5: 640 / 32 = 20, so 20x20.
- Top-down merge: P5 (20x20) is upsampled to 40x40 and added to lateral C4 to form P4; P4 is upsampled to 80x80 and added to lateral C3, and so on.
- A 32x32 pixel object spans 8 cells on P2 but only 1 cell on P5, which is why it is assigned to a fine level.

## Code Sketch

```csharp
// Pyramid level sizes for a square input.
static int[] PyramidSizes(int input, int[] strides)
{
    var sizes = new int[strides.Length];
    for (int i = 0; i < strides.Length; i++)
        sizes[i] = input / strides[i];
    return sizes;
}

Console.WriteLine(string.Join(", ",
    PyramidSizes(640, new[]{4, 8, 16, 32}))); // 160, 80, 40, 20
```

- An extra coarsest level P6 is sometimes added by strided convolution on P5 to cover very large objects.
- FPN is also used for instance segmentation and keypoint detection, not only box detection.
- Variants such as PANet add a second bottom-up path so low-level localization signals reach the top levels faster.

- Anchor scales are assigned per level so each level only handles a narrow size range, simplifying the regression targets.
- Memory cost is dominated by the finest level, which is why many detectors start the pyramid at stride 8 instead of 4.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

## Key Takeaways

- FPN merges deep semantics with shallow resolution via top-down + lateral paths.
- Every pyramid level is semantically strong, unlike raw backbone features.
- Small objects are detected on fine levels, large objects on coarse levels.
- It replaces expensive image pyramids with a cheap feature pyramid.
