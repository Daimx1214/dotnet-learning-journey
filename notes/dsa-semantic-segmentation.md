# Semantic Segmentation

Semantic segmentation assigns a class label to every pixel of an image, producing a dense mask the same size as the input: this pixel is road, that pixel is car, the rest is background. It differs from image classification (one label for the whole image) and from object detection (boxes around objects). A typical model is an encoder-decoder: the encoder downsamples to build semantic understanding with a large receptive field, and the decoder upsamples back to full resolution, often using skip connections to recover fine spatial detail lost during downsampling.

## How It Works

- The output is a label map with one class per pixel; the network actually outputs per-pixel class scores (logits) and the label is the argmax.
- Training uses per-pixel cross-entropy loss against a ground-truth mask.
- The encoder reduces spatial resolution while increasing channels, like a classification backbone.
- The decoder restores resolution with upsampling or transposed convolutions.
- Skip connections from encoder to decoder help recover precise boundaries.
- Semantic segmentation does not separate individual instances: two touching cars are one "car" region. Instance segmentation additionally gives each object its own mask, and panoptic segmentation combines both tasks.
- The standard metric is mean Intersection over Union (mIoU): compute IoU per class from pixel counts, then average over classes.

## Worked Example

Per-class pixel counts on a small test set (TP = correctly labeled pixels of the class, FP = pixels wrongly labeled as the class, FN = pixels of the class missed):

- Road: TP = 80, FP = 10, FN = 20. IoU = 80 / (80 + 10 + 20) = 80/110 = 0.7273.
- Car: TP = 30, FP = 5, FN = 15. IoU = 30 / (30 + 5 + 15) = 30/50 = 0.6000.
- Background: TP = 900, FP = 35, FN = 25. IoU = 900 / (900 + 35 + 25) = 900/960 = 0.9375.
- mIoU = (0.7273 + 0.6000 + 0.9375) / 3 = 0.7549, about 75.5%.
- Note how background dominates raw pixel accuracy but counts the same as car in mIoU, which is exactly why mIoU is preferred for imbalanced classes.

## Code Sketch

```csharp
// Mean IoU from per-class (TP, FP, FN) pixel counts.
static double MeanIoU((int Tp, int Fp, int Fn)[] classes)
{
    double sum = 0;
    foreach (var (tp, fp, fn) in classes)
        sum += (double)tp / (tp + fp + fn);
    return sum / classes.Length;
}

Console.WriteLine(MeanIoU(new[]{ (80,10,20), (30,5,15), (900,35,25) }));
// 0.7549...
```

- Dilated (atrous) convolutions enlarge the receptive field without downsampling, an alternative to encoder-decoder designs.
- Class imbalance is handled with weighted losses or by sampling patches containing rare classes more often.
- Boundary quality matters in applications like medical imaging, so some metrics score only pixels near class borders.

- Post-processing such as conditional random fields was historically used to sharpen mask boundaries.
- Test-time augmentation (flips, multiple scales) is a common cheap way to gain a little mIoU.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

## Key Takeaways

- Semantic segmentation labels every pixel; instances of a class are not separated.
- Encoder-decoder with skip connections balances context and boundary detail.
- mIoU averages per-class IoU so rare classes count as much as background.
- Instance and panoptic segmentation extend the idea to individual objects.
